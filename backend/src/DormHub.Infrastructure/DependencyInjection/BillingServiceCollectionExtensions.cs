using DormHub.Application.Features.Utilities.Queries;
using DormHub.Application.Billing;
using DormHub.Domain.Billing;
using DormHub.Infrastructure.Billing;
using DormHub.Infrastructure.Jobs;
using DormHub.Infrastructure.Pdf;
using DormHub.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace DormHub.Infrastructure.DependencyInjection;

public static class BillingServiceCollectionExtensions
{
    /// <summary>Call once from Program.cs: builder.Services.AddBilling();</summary>
    public static IServiceCollection AddBilling(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);   // skip this line if TV1 already registered TimeProvider

        services.AddSingleton<IUtilityPricingStrategy, TieredPricingStrategy>();
        services.AddSingleton<IReceiptPdfGenerator, ReceiptPdfGenerator>();

        services.AddScoped<IUtilityMeterReadingRepository, UtilityMeterReadingRepository>();
        services.AddScoped<IUtilityBillRepository, UtilityBillRepository>();
        services.AddScoped<ITariffRateRepository, TariffRateRepository>();
        services.AddScoped<IResidencyLookup, ResidencyLookup>();

        services.AddScoped<IUtilityReadRepository, UtilityReadRepository>();
        services.AddScoped<MeterReadingService>();
        services.AddScoped<UtilityBillingService>();
        services.AddScoped<TariffService>();

        services.AddHostedService<OverdueBillsHostedService>();   // optional
        return services;
    }
}
