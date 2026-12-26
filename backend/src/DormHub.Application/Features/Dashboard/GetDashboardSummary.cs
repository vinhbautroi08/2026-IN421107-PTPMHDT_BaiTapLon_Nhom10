using DormHub.Application.Common;
using DormHub.Domain.Common;
using MediatR;

namespace DormHub.Application.Features.Dashboard;

public record BuildingOccupancyDto(string BuildingName, int Capacity, int Occupied, double Rate);
public record MonthlyRevenueDto(string Month, decimal Collected, decimal Outstanding);
public record CurfewViolatorDto(string StudentCode, string FullName, int Count, DateTime LastAt);
public record DashboardSummaryDto(
    int TotalCapacity, int TotalOccupied, double OccupancyRate,
    decimal TotalCollected, decimal TotalOutstanding, int LateEntries30Days,
    IReadOnlyList<BuildingOccupancyDto> Buildings,
    IReadOnlyList<MonthlyRevenueDto> Months,
    IReadOnlyList<CurfewViolatorDto> TopViolators);

public record GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>;

public class GetDashboardSummaryQueryHandler(IDashboardReader reader, TimeProvider clock)
    : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery request, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var fromMonth = VietnamTime.ToLocal(now).AddMonths(-5).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

        // Chạy tuần tự: DbContext không cho phép truy vấn song song
        var rooms = await reader.GetRoomsAsync(ct);
        var bills = await reader.GetBillsAsync(fromMonth, ct);
        var late = await reader.GetLateEntriesAsync(now.AddDays(-30), ct);

        var buildings = rooms.GroupBy(r => r.BuildingName).OrderBy(g => g.Key)
            .Select(g =>
            {
                var cap = g.Sum(r => r.MaxCapacity);
                var occ = g.Sum(r => r.CurrentOccupancy);
                return new BuildingOccupancyDto(g.Key, cap, occ, Percent(occ, cap));
            }).ToList();

        var months = bills.GroupBy(b => b.BillingMonth).OrderBy(g => g.Key)
            .Select(g => new MonthlyRevenueDto(g.Key,
                g.Sum(b => b.PaidAmount),
                g.Sum(b => Math.Max(0, b.TotalAmount - b.PaidAmount))))
            .ToList();

        var violators = late.GroupBy(l => (l.StudentCode, l.FullName))
            .Select(g => new CurfewViolatorDto(g.Key.StudentCode, g.Key.FullName, g.Count(), g.Max(x => x.ScannedAt)))
            .OrderByDescending(v => v.Count).ThenByDescending(v => v.LastAt).Take(5).ToList();

        var capacity = buildings.Sum(b => b.Capacity);
        var occupied = buildings.Sum(b => b.Occupied);
        return new DashboardSummaryDto(capacity, occupied, Percent(occupied, capacity),
            months.Sum(m => m.Collected), months.Sum(m => m.Outstanding), late.Count,
            buildings, months, violators);
    }

    private static double Percent(int part, int whole) => whole == 0 ? 0 : Math.Round(part * 100.0 / whole, 1);
}
