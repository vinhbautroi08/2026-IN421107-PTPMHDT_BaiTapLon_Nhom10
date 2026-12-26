using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DormHub.Infrastructure.Persistence;

public class GatePassQrConfiguration : IEntityTypeConfiguration<GatePassQr>
{
    public void Configure(EntityTypeBuilder<GatePassQr> e)
    {
        e.ToTable("gate_pass_qrs");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.Property(x => x.TokenPayload).HasMaxLength(200);
        e.Property(x => x.SignatureHash).HasMaxLength(100);
        e.Ignore(x => x.Token);
        // xmin: 2 lượt quét đồng thời thì chỉ 1 lượt lưu được (BR-07)
        e.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
        e.HasIndex(x => x.ContractId).IsUnique().HasFilter("is_revoked = false");
        e.HasOne<Contract>().WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class GateAccessLogConfiguration : IEntityTypeConfiguration<GateAccessLog>
{
    public void Configure(EntityTypeBuilder<GateAccessLog> e)
    {
        e.ToTable("gate_access_logs");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(3);
        e.HasIndex(x => x.ScannedAt);
        e.HasOne<GatePassQr>().WithMany().HasForeignKey(x => x.GatePassQrId).OnDelete(DeleteBehavior.Restrict);
    }
}
