using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Persistence;
namespace SwiftSeat.Data.Repositories;
public class BookingRepository(SwiftSeatDbContext db):IBookingRepository
{
    public Task<Booking?> GetByIdAsync(int id,CancellationToken ct=default)=>GetWithTicketsAsync(id,ct);
    public async Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken ct=default)=>await db.Bookings.Include(b=>b.Tickets).ToListAsync(ct);
    public Task<bool> ExistsAsync(int id,CancellationToken ct=default)=>db.Bookings.AnyAsync(b=>b.BookingId==id,ct);
    public async Task AddAsync(Booking b,CancellationToken ct=default)=>await db.Bookings.AddAsync(b,ct);
    public void Update(Booking b)=>db.Bookings.Update(b);
    public Task<int> SaveChangesAsync(CancellationToken ct=default)=>db.SaveChangesAsync(ct);
    public async Task<IReadOnlyList<Booking>> GetByUserAsync(int userId,CancellationToken ct=default)=>await db.Bookings.Include(b=>b.Tickets).Where(b=>b.UserId==userId).ToListAsync(ct);
    public Task<Booking?> GetWithTicketsAsync(int bookingId,CancellationToken ct=default)=>db.Bookings.Include(b=>b.Tickets).SingleOrDefaultAsync(b=>b.BookingId==bookingId,ct);
    public Task<bool> IsSeatAllocatedAsync(int eventSeatId,CancellationToken ct=default)=>db.Tickets.AnyAsync(t=>t.EventSeatId==eventSeatId&&t.Status=="Active",ct);
}
