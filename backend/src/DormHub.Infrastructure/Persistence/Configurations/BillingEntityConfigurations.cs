using DormHub.Domain.Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DormHub.Infrastructure.Persistence.Configurations;

// NOTE: column names assume TV1 enabled snake_case naming (EFCore.NamingConventions: UseSnakeCaseNamingConvention()).
// If not, add .HasColumnName("...") yourself, or ask TV1 to enable it once for the whole project.

internal static class BillingConverters
{
    public static readonly ValueConverter<BillingMonth, string> Month =
        new(month => month.ToString(), text => BillingMonth.Parse(text));
}

public class TariffRateConfiguration : IEntityTypeConfiguration<TariffRate>
{
    public void Configure(EntityTypeBuilder<TariffRate> b)
    {
        b.ToTable("tariff_rates");
        b.HasKey(x => x.Id);
        b.Property(x => x.UtilityType).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.FromUnit).HasPrecision(18, 2);
        b.Property(x => x.ToUnit).HasPrecision(18, 2);
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.HasIndex(x => new { x.UtilityType, x.EffectiveFrom, x.TierOrder }).IsUnique();
    }
}

public class UtilityMeterReadingConfiguration : IEntityTypeConfiguration<UtilityMeterReading>
{
    public void Configure(EntityTypeBuilder<UtilityMeterReading> b)
    {
        b.ToTable("utility_meter_readings");
        b.HasKey(x => x.Id);
        b.Property(x => x.BillingMonth).HasConversion(BillingConverters.Month).HasMaxLength(7).IsRequired();
        b.Ignore(x => x.ElectricUsage);
        b.Ignore(x => x.WaterUsage);

        // BR-05 enforced in the database as well: one reading per room per month, even under concurrent requests.
        b.HasIndex(x => new { x.RoomId, x.BillingMonth }).IsUnique();

        // When TV2's Room entity exists: b.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId);
    }
}

public class UtilityBillConfiguration : IEntityTypeConfiguration<UtilityBill>
{
    public void Configure(EntityTypeBuilder<UtilityBill> b)
    {
        b.ToTable("utility_bills");
        b.HasKey(x => x.Id);
        b.Property(x => x.BillingMonth).HasConversion(BillingConverters.Month).HasMaxLength(7).IsRequired();
        b.Property(x => x.ElectricAmount).HasPrecision(18, 0);
        b.Property(x => x.WaterAmount).HasPrecision(18, 0);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        // These values are computed from the shares, so they are not columns.
        b.Ignore(x => x.BaseAmount);
        b.Ignore(x => x.PenaltyAmount);
        b.Ignore(x => x.TotalAmount);
        b.Ignore(x => x.PaidAmount);
        b.Ignore(x => x.Balance);

        // BR-05: one bill per room per month.
        b.HasIndex(x => new { x.RoomId, x.BillingMonth }).IsUnique();
        b.HasIndex(x => x.DueDate);

        b.HasMany(x => x.Shares).WithOne().HasForeignKey(s => s.UtilityBillId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Payments).WithOne().HasForeignKey(p => p.UtilityBillId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Shares).UsePropertyAccessMode(PropertyAccessMode.Field);     // uses the private _shares list
        b.Navigation(x => x.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);   // uses the private _payments list

        // Optional (two staff confirming payments on the same bill at once): optimistic concurrency with PostgreSQL xmin.
        // b.Property<uint>("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}

public class StudentBillShareConfiguration : IEntityTypeConfiguration<StudentBillShare>
{
    public void Configure(EntityTypeBuilder<StudentBillShare> b)
    {
        b.ToTable("student_bill_shares");
        b.HasKey(x => x.Id);
        b.Property(x => x.ShareAmount).HasPrecision(18, 0);
        b.Property(x => x.PenaltyAmount).HasPrecision(18, 0);
        b.Property(x => x.PaidAmount).HasPrecision(18, 0);
        b.Ignore(x => x.AmountDue);
        b.Ignore(x => x.Balance);
        b.Ignore(x => x.IsSettled);

        b.HasIndex(x => new { x.UtilityBillId, x.StudentId }).IsUnique();
        b.HasIndex(x => x.StudentId);   // BR-06 looks up the debts of a student
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("payments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Amount).HasPrecision(18, 0);
        b.Property(x => x.Method).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.TransactionCode).HasMaxLength(100);
        b.Property(x => x.ReceiptNo).HasMaxLength(40).IsRequired();

        b.HasIndex(x => x.ReceiptNo).IsUnique();
        b.HasIndex(x => x.StudentId);
        b.HasOne<StudentBillShare>().WithMany().HasForeignKey(x => x.StudentBillShareId).OnDelete(DeleteBehavior.Restrict);
    }
}
