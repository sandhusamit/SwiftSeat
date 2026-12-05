using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Repositories;

public interface IBookingRepository : IRepository<Booking>
{
    Task<IReadOnlyList<Booking>> GetByUserAsync(
        int userId,
        CancellationToken ct = default);

    Task<Booking?> GetWithTicketsAsync(
        int bookingId,
        CancellationToken ct = default);

    Task<bool> IsSeatAllocatedAsync(
        int eventSeatId,
        CancellationToken ct = default);
}
