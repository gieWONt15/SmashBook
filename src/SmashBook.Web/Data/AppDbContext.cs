using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Models;

namespace SmashBook.Web.Data;

/// <summary>
/// Kontekst EF Core: tabele Identity + model domenowy rezerwacji.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ServiceCategory>(entity =>
        {
            entity.HasIndex(c => c.Name).IsUnique();
            entity.HasData(SeedData.Categories);
        });

        builder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(10, 2);

            entity.HasOne(s => s.Category)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(SeedData.Services);
        });

        builder.Entity<TimeSlot>(entity =>
        {
            entity.HasOne(t => t.Service)
                .WithMany(s => s.TimeSlots)
                .HasForeignKey(t => t.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => new { t.ServiceId, t.StartTime });
        });

        builder.Entity<Reservation>(entity =>
        {
            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(r => r.TotalPrice).HasPrecision(10, 2);

            entity.HasOne(r => r.User)
                .WithMany(u => u.Reservations)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.Service)
                .WithMany(s => s.Reservations)
                .HasForeignKey(r => r.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.TimeSlot)
                .WithMany(t => t.Reservations)
                .HasForeignKey(r => r.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.Date);
        });
    }
}
