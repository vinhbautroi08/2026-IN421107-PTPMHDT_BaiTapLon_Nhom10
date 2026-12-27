using DormHub.Application.Shared;
using DormHub.Domain.Billing;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence;

public class DormHubDbContext(DbContextOptions<DormHubDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<TariffRate> TariffRates => Set<TariffRate>();
    public DbSet<UtilityMeterReading> UtilityMeterReadings => Set<UtilityMeterReading>();
    public DbSet<UtilityBill> UtilityBills => Set<UtilityBill>();
    public DbSet<StudentBillShare> StudentBillShares => Set<StudentBillShare>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DormHubDbContext).Assembly);
        // Ids are generated in the domain, not by the database.
        foreach (var type in modelBuilder.Model.GetEntityTypes())
            if (type.FindProperty("Id") is { } id)
                id.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
    }
}
