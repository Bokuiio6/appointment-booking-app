using Mawaeed.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Mawaeed.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Service> Services => Set<Service>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();
    public DbSet<ClosedDay> ClosedDays => Set<ClosedDay>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(120).IsRequired();
            entity.Property(s => s.ShortDescription).HasMaxLength(240).IsRequired();
            entity.Property(s => s.Price).HasColumnType("decimal(10,2)");
            entity.HasIndex(s => s.Slug).IsUnique();
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.CustomerName).HasMaxLength(120).IsRequired();
            entity.Property(b => b.CustomerPhone).HasMaxLength(32).IsRequired();
            entity.Property(b => b.CustomerEmail).HasMaxLength(160);
            entity.Property(b => b.Notes).HasMaxLength(500);
            entity.Property(b => b.Reference).HasMaxLength(12).IsRequired();
            entity.HasIndex(b => b.Reference).IsUnique();
            entity.HasIndex(b => b.StartAtUtc);
            entity.HasIndex(b => new { b.Status, b.StartAtUtc });

            entity.HasOne(b => b.Service)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(b => new { b.ServiceId, b.StartAtUtc })
                .IsUnique()
                .HasFilter("\"Status\" <> 2")
                .HasDatabaseName("IX_Bookings_Service_Slot_Active");
        });

        modelBuilder.Entity<WorkingHour>(entity =>
        {
            entity.HasIndex(w => w.Day).IsUnique();
        });

        modelBuilder.Entity<ClosedDay>(entity =>
        {
            entity.Property(c => c.Reason).HasMaxLength(160).IsRequired();
            entity.HasIndex(c => c.Date).IsUnique();
        });
    }
}
