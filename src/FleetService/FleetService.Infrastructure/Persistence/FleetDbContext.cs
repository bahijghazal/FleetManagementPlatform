using FleetService.Domain.Entities;
using FleetService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace FleetService.Infrastructure.Persistence;

public sealed class FleetDbContext : DbContext
{
    public FleetDbContext(DbContextOptions<FleetDbContext> options) : base(options) { }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Vehicle
        modelBuilder.Entity<Vehicle>(b =>
        {
            b.HasKey(v => v.Id);
            b.Property(v => v.Id).ValueGeneratedNever();

            b.OwnsOne(v => v.PlateNumber, pn =>
            {
                pn.Property(p => p.Value)
                  .HasColumnName("PlateNumber")
                  .HasMaxLength(20)
                  .IsRequired();
                pn.HasIndex(p => p.Value).IsUnique();
            });

            b.Property(v => v.Model).HasMaxLength(100).IsRequired();
            b.Property(v => v.Year).IsRequired();
            b.Property(v => v.Type).HasConversion<string>().IsRequired();
            b.Property(v => v.Status).HasConversion<string>().IsRequired();
            b.Property(v => v.Mileage).HasPrecision(10, 2);
            b.Property(v => v.DriverId);
            b.Ignore(v => v.DomainEvents);
        });

        // Driver
        modelBuilder.Entity<Driver>(b =>
        {
            b.HasKey(d => d.Id);
            b.Property(d => d.Id).ValueGeneratedNever();

            b.OwnsOne(d => d.LicenseNumber, ln =>
            {
                ln.Property(l => l.Value)
                  .HasColumnName("LicenseNumber")
                  .HasMaxLength(50)
                  .IsRequired();
                ln.HasIndex(l => l.Value).IsUnique();
            });

            b.Property(d => d.FirstName).HasMaxLength(100).IsRequired();
            b.Property(d => d.LastName).HasMaxLength(100).IsRequired();
            b.Property(d => d.LicenseExpiry).IsRequired();
            b.Property(d => d.Status).HasConversion<string>().IsRequired();
            b.Property(d => d.VehicleId);
            b.Ignore(d => d.DomainEvents);
        });
    }
}