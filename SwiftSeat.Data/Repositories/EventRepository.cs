using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Persistence;
namespace SwiftSeat.Data.Repositories;
public class EventRepository(SwiftSeatDbContext db) : IEventRepository
{
    public Task<Event?> GetByIdAsync(int id, CancellationToken ct = default) => db.Events.FindAsync(new object[]{id}, ct).AsTask();
    public async Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct = default) => await db.Events.ToListAsync(ct);
    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => db.Events.AnyAsync(e=>e.EventId==id,ct);
    public async Task AddAsync(Event e, CancellationToken ct = default) => await db.Events.AddAsync(e,ct);
    public void Update(Event e) => db.Events.Update(e);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    public async Task<IReadOnlyList<Event>> GetPublishedAsync(string? category=null,string? city=null,DateTime? fromUtc=null,CancellationToken ct=default)
    { var q=db.Events.Where(e=>e.Status=="Published"); if(category!=null)q=q.Where(e=>e.Category==category);if(city!=null)q=q.Where(e=>e.Venue.City==city);if(fromUtc!=null)q=q.Where(e=>e.StartAtUtc>=fromUtc);return await q.OrderBy(e=>e.StartAtUtc).ToListAsync(ct); }
    public async Task<IReadOnlyList<Event>> GetByOrganizerAsync(int organizerId,CancellationToken ct=default)=>await db.Events.Where(e=>e.OrganizerId==organizerId).ToListAsync(ct);
    public async Task<IReadOnlyList<EventSeat>> GetSeatsAsync(int eventId,CancellationToken ct=default)=>await db.EventSeats.Include(s=>s.TicketCategory).Where(s=>s.EventId==eventId).ToListAsync(ct);
}
