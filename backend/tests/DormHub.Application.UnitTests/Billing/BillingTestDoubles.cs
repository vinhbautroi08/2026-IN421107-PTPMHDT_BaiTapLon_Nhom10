using DormHub.Application.Billing;
using DormHub.Application.Shared;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

// Hand-written in-memory test doubles. They keep the tests short and need no mocking library.

public sealed class FakeTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    public void SetUtcNow(DateTimeOffset value) => _now = value;
    public override DateTimeOffset GetUtcNow() => _now;
}

public sealed class FakeCurrentUser : ICurrentUser
{
    public Guid UserId { get; } = Guid.NewGuid();
    public string Role { get; set; } = "Manager";
    public Guid? StudentId { get; set; }
}

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }
    public Task<int> SaveChangesAsync(CancellationToken ct = default) { SaveCount++; return Task.FromResult(1); }
}

public sealed class FakeAuditLogger : IAuditLogger
{
    public List<string> Actions { get; } = new();
    public Task LogAsync(string action, string entityName, string entityId, object? details = null, CancellationToken ct = default)
    {
        Actions.Add(action);
        return Task.CompletedTask;
    }
}

public sealed class FakeReadingRepository : IUtilityMeterReadingRepository
{
    public List<UtilityMeterReading> Items { get; } = new();

    public Task<UtilityMeterReading?> GetAsync(Guid roomId, BillingMonth month, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(r => r.RoomId == roomId && r.BillingMonth == month));

    public Task<UtilityMeterReading?> GetLatestBeforeAsync(Guid roomId, BillingMonth month, CancellationToken ct = default) =>
        Task.FromResult(Items.Where(r => r.RoomId == roomId && r.BillingMonth < month)
                             .OrderByDescending(r => r.BillingMonth).FirstOrDefault());

    public Task AddAsync(UtilityMeterReading reading, CancellationToken ct = default)
    {
        Items.Add(reading);
        return Task.CompletedTask;
    }
}

public sealed class FakeBillRepository : IUtilityBillRepository
{
    public List<UtilityBill> Items { get; } = new();

    public Task<bool> ExistsAsync(Guid roomId, BillingMonth month, CancellationToken ct = default) =>
        Task.FromResult(Items.Any(b => b.RoomId == roomId && b.BillingMonth == month));

    public Task<UtilityBill?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(b => b.Id == id));

    public Task AddAsync(UtilityBill bill, CancellationToken ct = default)
    {
        Items.Add(bill);
        return Task.CompletedTask;
    }

    public Task<bool> StudentHasOutstandingBalanceAsync(Guid studentId, CancellationToken ct = default) =>
        Task.FromResult(Items.Any(b => b.HasOutstandingBalance(studentId)));

    public Task<IReadOnlyList<UtilityBill>> ListUnsettledPastDueAsync(DateOnly today, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<UtilityBill>>(Items.Where(b => b.Status != BillStatus.Paid && b.DueDate < today).ToList());
}

public sealed class FakeTariffRepository : ITariffRateRepository
{
    public List<TariffRate> Items { get; } = new();

    /// <summary>The tariff used by the tests: electric 2,000 / 2,500 / 3,000 and water 7,000 / 9,000 / 12,000.</summary>
    public static FakeTariffRepository WithDefaultTariff()
    {
        var repo = new FakeTariffRepository();
        var from = new DateOnly(2026, 1, 1);
        repo.Items.AddRange(new[]
        {
            TariffRate.Create(UtilityType.Electric, 1, 0, 100, 2000, from),
            TariffRate.Create(UtilityType.Electric, 2, 100, 200, 2500, from),
            TariffRate.Create(UtilityType.Electric, 3, 200, null, 3000, from),
            TariffRate.Create(UtilityType.Water, 1, 0, 10, 7000, from),
            TariffRate.Create(UtilityType.Water, 2, 10, 20, 9000, from),
            TariffRate.Create(UtilityType.Water, 3, 20, null, 12000, from)
        });
        return repo;
    }

    public Task<IReadOnlyList<TariffRate>> GetEffectiveTiersAsync(UtilityType type, DateOnly asOf, CancellationToken ct = default)
    {
        var candidates = Items.Where(t => t.UtilityType == type && t.EffectiveFrom <= asOf).ToList();
        if (candidates.Count == 0) return Task.FromResult<IReadOnlyList<TariffRate>>(new List<TariffRate>());

        var newest = candidates.Max(t => t.EffectiveFrom);
        return Task.FromResult<IReadOnlyList<TariffRate>>(candidates.Where(t => t.EffectiveFrom == newest).OrderBy(t => t.TierOrder).ToList());
    }

    public Task<bool> ExistsAsync(UtilityType type, DateOnly effectiveFrom, CancellationToken ct = default) =>
        Task.FromResult(Items.Any(t => t.UtilityType == type && t.EffectiveFrom == effectiveFrom));

    public Task AddRangeAsync(IEnumerable<TariffRate> tiers, CancellationToken ct = default)
    {
        Items.AddRange(tiers);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TariffRate>> ListAsync(UtilityType? type, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TariffRate>>(Items.Where(t => type is null || t.UtilityType == type).ToList());
}

public sealed class FakeResidencyLookup(Guid roomId, Guid studentA, Guid studentB, Guid studentC, bool noResidents = false)
    : IResidencyLookup
{
    public Task<string?> GetRoomNumberAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult<string?>(id == roomId ? "A-204" : null);

    public Task<IReadOnlyList<ResidencyRecord>> GetResidentsAsync(Guid id, BillingMonth month, CancellationToken ct = default)
    {
        if (noResidents) return Task.FromResult<IReadOnlyList<ResidencyRecord>>(new List<ResidencyRecord>());

        IReadOnlyList<ResidencyRecord> records = new List<ResidencyRecord>
        {
            new(studentA, new DateOnly(2025, 9, 1), new DateOnly(2026, 6, 30)),   // stays the whole of February
            new(studentB, new DateOnly(2026, 2, 10), new DateOnly(2026, 8, 1)),   // moves in on 10 February
            new(studentC, new DateOnly(2025, 9, 1), new DateOnly(2026, 2, 5))     // leaves on 5 February
        };
        return Task.FromResult(records);
    }

    public Task<IReadOnlyDictionary<Guid, string>> GetStudentNamesAsync(IEnumerable<Guid> studentIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(studentIds.ToDictionary(id => id, id => "Student " + id.ToString()[..4]));
}

public sealed class FakeReceiptGenerator : IReceiptPdfGenerator
{
    public ReceiptModel? LastModel { get; private set; }

    public byte[] Generate(ReceiptModel model)
    {
        LastModel = model;
        return new byte[] { 1, 2, 3 };
    }
}
