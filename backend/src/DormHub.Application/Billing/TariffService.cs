using MediatR;
using DormHub.Application.Shared;
using DormHub.Domain.Billing;

namespace DormHub.Application.Billing;

public sealed record TariffTierInput(decimal FromUnit, decimal? ToUnit, decimal UnitPrice);

public sealed record CreateTariffCommand(string UtilityType, DateOnly EffectiveFrom, IReadOnlyList<TariffTierInput> Tiers) : IRequest<TariffDto>;

public sealed record TariffTierDto(int TierOrder, decimal FromUnit, decimal? ToUnit, decimal UnitPrice);

public sealed record TariffDto(string UtilityType, DateOnly EffectiveFrom, IReadOnlyList<TariffTierDto> Tiers);

/// <summary>FR-02.4: manage the progressive tariff tables. Old bills are never touched because tariffs are versioned by EffectiveFrom.</summary>
public class TariffService(
    ITariffRateRepository tariffs,
    IUtilityPricingStrategy pricing,
    IUnitOfWork unitOfWork,
    IAuditLogger auditLogger)
{
    public async Task<TariffDto> CreateAsync(CreateTariffCommand command, CancellationToken ct = default)
    {
        if (!Enum.TryParse<UtilityType>(command.UtilityType, ignoreCase: true, out var type) || !Enum.IsDefined(type))
            throw new InvalidTariffException("Utility type must be Electric or Water.");
        if (command.Tiers.Count == 0)
            throw new InvalidTariffException("At least one tier is required.");
        if (command.Tiers[^1].ToUnit is not null)
            throw new InvalidTariffException("The last tier must have no upper limit (ToUnit = null).");

        if (await tariffs.ExistsAsync(type, command.EffectiveFrom, ct))
            throw new DuplicateTariffException($"A {type} tariff effective from {command.EffectiveFrom:yyyy-MM-dd} already exists.");

        var tiers = command.Tiers
            .Select((t, index) => TariffRate.Create(type, index + 1, t.FromUnit, t.ToUnit, t.UnitPrice, command.EffectiveFrom))
            .ToList();

        pricing.Calculate(0, tiers);   // dry run: throws InvalidTariffException when the tiers are not continuous

        await tariffs.AddRangeAsync(tiers, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await auditLogger.LogAsync("CREATE_TARIFF", nameof(TariffRate), $"{type}:{command.EffectiveFrom:yyyy-MM-dd}",
            new { Type = type.ToString(), command.EffectiveFrom, TierCount = tiers.Count }, ct);

        return ToDto(type, command.EffectiveFrom, tiers);
    }

    public async Task<IReadOnlyList<TariffDto>> ListAsync(string? utilityType, CancellationToken ct = default)
    {
        UtilityType? filter = null;
        if (!string.IsNullOrWhiteSpace(utilityType))
        {
            if (!Enum.TryParse<UtilityType>(utilityType, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                throw new InvalidTariffException("Utility type must be Electric or Water.");
            filter = parsed;
        }

        var all = await tariffs.ListAsync(filter, ct);
        return all
            .GroupBy(t => new { t.UtilityType, t.EffectiveFrom })
            .OrderByDescending(g => g.Key.EffectiveFrom)
            .ThenBy(g => g.Key.UtilityType)
            .Select(g => ToDto(g.Key.UtilityType, g.Key.EffectiveFrom, g.ToList()))
            .ToList();
    }

    private static TariffDto ToDto(UtilityType type, DateOnly effectiveFrom, IEnumerable<TariffRate> tiers) =>
        new(type.ToString(), effectiveFrom,
            tiers.OrderBy(t => t.TierOrder).Select(t => new TariffTierDto(t.TierOrder, t.FromUnit, t.ToUnit, t.UnitPrice)).ToList());
}
