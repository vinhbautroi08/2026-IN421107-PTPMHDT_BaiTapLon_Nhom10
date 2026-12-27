using DormHub.Application.Shared;
using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DormHub.Infrastructure.Persistence;

public class DormHubDbContext(DbContextOptions<DormHubDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Contract> Contracts => Set<Contract>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DormHubDbContext).Assembly);

        // Id được tạo ở Domain, không phải ở database
        foreach (var type in modelBuilder.Model.GetEntityTypes())
            if (type.FindProperty("Id") is { } id)
                id.ValueGenerated = ValueGenerated.Never;
    }
}
