using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Persistence;

public class SwiftSeatDbContext : DbContext
{
    public SwiftSeatDbContext(
        DbContextOptions<SwiftSeatDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<EventSeat> EventSeats => Set<EventSeat>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(SwiftSeatDbContext).Assembly);
    }
}
