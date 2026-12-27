using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DormHub.Infrastructure.Persistence.Configurations;

public sealed class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> builder)
    {
        builder.ToTable("buildings");
        builder.Ignore(x => x.DomainEvents);
        builder.Property(x => x.Code).HasMaxLength(20);
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.GenderPolicy).HasConversion<string>();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("dorm_rooms");
        builder.Ignore(x => x.DomainEvents);
        builder.Property(x => x.RoomNumber).HasMaxLength(20);
        builder.Property(x => x.GenderType).HasConversion<string>();
        builder.Property(x => x.Status).HasConversion<string>();
        builder.Property(x => x.MonthlyRentFee).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.BuildingId, x.RoomNumber }).IsUnique();
        builder.HasOne<Building>().WithMany().HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);

        // NFR-02: dùng cột hệ thống xmin để chống race condition
        builder.Property<uint>("xmin").IsRowVersion();
    }
}

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("students");
        builder.Ignore(x => x.DomainEvents);
        builder.Property(x => x.StudentCode).HasMaxLength(20);
        builder.Property(x => x.FullName).HasMaxLength(100);
        builder.Property(x => x.Gender).HasConversion<string>();
        builder.HasIndex(x => x.StudentCode).IsUnique();
    }
}

public sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ToTable("contracts");
        builder.Ignore(x => x.DomainEvents);
        builder.Property(x => x.ContractCode).HasMaxLength(30);
        builder.Property(x => x.StudentId).HasColumnName("student_id");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
        builder.Property(x => x.DepositAmount).HasPrecision(18, 2);
        builder.HasIndex(x => x.ContractCode).IsUnique();
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);

        // BR-02: mỗi sinh viên tối đa 1 hợp đồng Active
        builder.HasIndex(x => x.StudentId)
            .IsUnique()
            .HasFilter("status = 'Active'")
            .HasDatabaseName("ux_contracts_student_active");
    }
}
