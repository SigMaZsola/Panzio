using Microsoft.EntityFrameworkCore;
using Panzio.Models.Panzio.Models;
using Panzio.Models;

namespace Panzio.Data
{
    public class PanzioContext : DbContext
    {
        public PanzioContext(DbContextOptions<PanzioContext> options) : base(options) { }

        public DbSet<RoomType> RoomTypes => Set<RoomType>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<Guest> Guests => Set<Guest>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Review> Reviews => Set<Review>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<Room>()
                .HasOne(r => r.RoomType)
                .WithMany(rt => rt.Rooms)
                .HasForeignKey(r => r.RoomTypeId)
                .OnDelete(DeleteBehavior.Restrict);

    
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Guest)
                .WithMany(g => g.Bookings)
                .HasForeignKey(b => b.GuestId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<Review>()
                .HasOne(rv => rv.Booking)
                .WithOne(b => b.Review)
                .HasForeignKey<Review>(rv => rv.BookingId)
                .OnDelete(DeleteBehavior.Cascade);


            modelBuilder.Entity<Booking>()
                .Property(b => b.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<RoomType>()
                .Property(roomType => roomType.PricePerNight)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .ToTable("Bookings", table =>
                {
                    table.HasCheckConstraint("CK_Bookings_Dates", "CheckOut > CheckIn");
                    table.HasCheckConstraint("CK_Bookings_GuestCount", "NumberOfGuests > 0");
                    table.HasCheckConstraint("CK_Bookings_TotalPrice", "TotalPrice >= 0");
                });

            modelBuilder.Entity<Review>()
                .ToTable("Reviews", table =>
                    table.HasCheckConstraint("CK_Reviews_Rating", "Rating BETWEEN 1 AND 5"));
        }
    }
}