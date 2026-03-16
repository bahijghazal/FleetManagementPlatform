using FleetManagementPlatform.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using TripService.Domain.Entities;

namespace TripService.Infrastructure.Persistence;

public sealed class TripDbContext : DbContext
{
    public TripDbContext(DbContextOptions<TripDbContext> options) : base(options) { }

    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripLog> TripLogs => Set<TripLog>();
    public DbSet<VehicleCache> VehicleCaches => Set<VehicleCache>();
    public DbSet<DriverCache> DriverCaches => Set<DriverCache>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Trip>(b =>
        {
            b.HasKey(t => t.Id);
            b.Property(t => t.Id).ValueGeneratedNever();
            b.Property(t => t.Status).HasConversion<string>().IsRequired();
            b.Property(t => t.VehicleId);
            b.Property(t => t.DriverId);
            b.Property(t => t.StartTime);
            b.Property(t => t.EndTime);
            b.Property(t => t.DistanceKm).HasPrecision(10, 2);

            b.OwnsOne(t => t.StartLocation, loc =>
            {
                loc.Property(l => l.Latitude).HasColumnName("StartLatitude");
                loc.Property(l => l.Longitude).HasColumnName("StartLongitude");
                loc.Property(l => l.Address).HasColumnName("StartAddress").HasMaxLength(500);
            });

            b.OwnsOne(t => t.EndLocation, loc =>
            {
                loc.Property(l => l.Latitude).HasColumnName("EndLatitude");
                loc.Property(l => l.Longitude).HasColumnName("EndLongitude");
                loc.Property(l => l.Address).HasColumnName("EndAddress").HasMaxLength(500);
            });

            b.OwnsOne(t => t.Cost, c =>
            {
                c.Property(m => m.Amount).HasColumnName("CostAmount").HasPrecision(10, 2);
                c.Property(m => m.Currency).HasColumnName("CostCurrency").HasMaxLength(3);
            });

            b.HasMany(t => t.Logs)
             .WithOne()
             .HasForeignKey(l => l.TripId)
             .OnDelete(DeleteBehavior.Cascade);

            b.Ignore(t => t.DomainEvents);
        });

        modelBuilder.Entity<TripLog>(b =>
        {
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.TripId).IsRequired();
            b.Property(l => l.Timestamp).IsRequired();
            b.Property(l => l.Speed).HasPrecision(6, 2);

            b.OwnsOne(l => l.Location, loc =>
            {
                loc.Property(x => x.Latitude).HasColumnName("Latitude");
                loc.Property(x => x.Longitude).HasColumnName("Longitude");
                loc.Property(x => x.Address).HasColumnName("Address").HasMaxLength(500);
            });

            b.Ignore(l => l.DomainEvents);
        });

        modelBuilder.Entity<VehicleCache>(b =>
        {
            b.HasKey(v => v.VehicleId);
            b.Property(v => v.VehicleId).ValueGeneratedNever();
            b.Property(v => v.Status).HasMaxLength(50).IsRequired();
            b.Property(v => v.Type).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<DriverCache>(b =>
        {
            b.HasKey(d => d.DriverId);
            b.Property(d => d.DriverId).ValueGeneratedNever();
            b.Property(d => d.Status).HasMaxLength(50).IsRequired();
        });
    }
}