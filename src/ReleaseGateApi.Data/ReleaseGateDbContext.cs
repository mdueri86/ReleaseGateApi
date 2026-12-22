using Microsoft.EntityFrameworkCore;
using ReleaseGateApi.Domain.Entities;

namespace ReleaseGateApi.Data;

public sealed class ReleaseGateDbContext : DbContext
{
    public ReleaseGateDbContext(DbContextOptions<ReleaseGateDbContext> options)
        : base(options)
    {
    }

    public DbSet<Release> Releases => Set<Release>();

    public DbSet<QualityGateCheck> QualityGateChecks => Set<QualityGateCheck>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Release>(entity =>
        {
            entity.HasKey(release => release.Id);
            // Domain assigns Guid keys, so EF must INSERT new rows instead of treating them as existing.
            entity.Property(release => release.Id).ValueGeneratedNever();
            entity.Property(release => release.ServiceName).HasMaxLength(100).IsRequired();
            entity.Property(release => release.Version).HasMaxLength(50).IsRequired();
            entity.Property(release => release.CommitSha).HasMaxLength(40).IsRequired();
            entity.Property(release => release.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasMany(release => release.Checks)
                .WithOne(check => check.Release)
                .HasForeignKey(check => check.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QualityGateCheck>(entity =>
        {
            entity.HasKey(check => check.Id);
            entity.Property(check => check.Id).ValueGeneratedNever();
            entity.Property(check => check.GateName).HasConversion<string>().HasMaxLength(40);
            entity.Property(check => check.Details).HasMaxLength(500);
        });
    }
}
