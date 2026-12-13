using MeetingRoomBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomBooking.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Name)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(r => r.Capacity)
                .IsRequired();
            entity.Property(r => r.Floor)
                .IsRequired();
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.RoomId)
                .IsRequired();
            entity.Property(b => b.Title)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(b => b.BookedBy)
                .IsRequired()
                .HasMaxLength(150);
            entity.Property(b => b.StartTime)
                .IsRequired();
            entity.Property(b => b.EndTime)
                .IsRequired();
            entity.Property(b => b.CreatedAt)
                .IsRequired();

            entity.HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(b => new { b.RoomId, b.StartTime })
                .HasDatabaseName("IX_Bookings_RoomId_StartTime");
        });
    }
}
