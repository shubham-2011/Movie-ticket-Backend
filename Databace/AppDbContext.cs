using dotnet_movie_api.Module;
using Microsoft.EntityFrameworkCore;
namespace dotnet_movie_api.Databace
{
    public class AppDbContext : DbContext
    {

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Movie> Movies { get; set; }
       // public DbSet<Cinema> Cinemas { get; set; }
      
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Screen> Screens { get; set; }
        public DbSet<Theater> Theaters { get; set; }
        public DbSet<Showtime> Showtimes { get; set; }
        public DbSet<Admin> Admins { get; set; }
      
        public DbSet<BookingSeat> BookingSeats { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Booking> Bookings { get; internal set; }
        public DbSet<Location> Locations { get; internal set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<SeatHold> SeatHolds { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // This forces EF to look for "Theators" table instead of "theaters"
            //  modelBuilder.Entity<Theator>().ToTable("Theators");
            modelBuilder.Entity<Theater>().ToTable("Theaters");
            modelBuilder.Entity<Theater>()
                .Property(theater => theater.FormattedAddress)
                .HasMaxLength(500);
            modelBuilder.Entity<Theater>()
                .Property(theater => theater.Locality)
                .HasMaxLength(120);
            modelBuilder.Entity<Theater>()
                .Property(theater => theater.PostalCode)
                .HasMaxLength(15);
            modelBuilder.Entity<Theater>()
                .Property(theater => theater.GooglePlaceId)
                .HasMaxLength(255);
            modelBuilder.Entity<Screen>()
                .Property(screen => screen.LayoutStyle)
                .HasMaxLength(20)
                .HasDefaultValue("Rectangular");
            modelBuilder.Entity<Location>()
                .Property(location => location.CountryCode)
                .HasMaxLength(2)
                .HasDefaultValue("IN");
            // It is good practice to do the same for Screens
            modelBuilder.Entity<Screen>().ToTable("Screens");

            modelBuilder.Entity<Movie>()
                .Property(m => m.Genre)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                );

            modelBuilder.Entity<Admin>()
                .HasIndex(admin => admin.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(user => user.Email)
                .IsUnique();

            modelBuilder.Entity<Booking>()
                .HasIndex(booking => booking.ShowtimeId);

            modelBuilder.Entity<BookingSeat>()
                .HasIndex(bookingSeat => new { bookingSeat.BookingId, bookingSeat.SeatId })
                .IsUnique();

            modelBuilder.Entity<SeatHold>()
                .HasIndex(hold => new { hold.ShowtimeId, hold.SeatId })
                .IsUnique();
            modelBuilder.Entity<SeatHold>()
                .HasIndex(hold => hold.ExpiresAt);
            modelBuilder.Entity<SeatHold>()
                .HasIndex(hold => hold.LockToken);

            base.OnModelCreating(modelBuilder);
        }
    }
}

