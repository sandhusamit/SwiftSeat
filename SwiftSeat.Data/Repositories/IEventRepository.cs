using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Repositories;

public interface IEventRepository : IRepository<Event>
{
    Task<IReadOnlyList<Event>> GetPublishedAsync(
        string? category = null,
        string? city = null,
        DateTime? fromUtc = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<Event>> GetByOrganizerAsync(
        int organizerId,
        CancellationToken ct = default);

    Task<IReadOnlyList<EventSeat>> GetSeatsAsync(
        int eventId,
        CancellationToken ct = default);
}
