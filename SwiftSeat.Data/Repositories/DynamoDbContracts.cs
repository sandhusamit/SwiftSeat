namespace SwiftSeat.Data.Repositories;

public record SeatInventoryItem(
    int EventId,
    int EventSeatId,
    string Status,
    int? BookingId,
    DateTime UpdatedAtUtc
);

public record SeatHoldItem(
    int EventId,
    int EventSeatId,
    string HoldId,
    int HeldByUserId,
    long ExpiresAt
);

public record ActivityLogItem(
    int UserId,
    string ActivityKey,
    string Action,
    string EntityId,
    DateTime CreatedAtUtc,
    string? Details
);

public interface ISeatInventoryRepository
{
    Task<SeatInventoryItem?> GetAsync(
        int eventId,
        int eventSeatId,
        CancellationToken ct = default);

    Task<IReadOnlyList<SeatInventoryItem>> GetByEventAsync(
        int eventId,
        CancellationToken ct = default);

    Task SaveAsync(
        SeatInventoryItem item,
        CancellationToken ct = default);
}

public interface ISeatHoldRepository
{
    Task<SeatHoldItem?> GetAsync(
        int eventId,
        int eventSeatId,
        CancellationToken ct = default);

    Task<bool> TryAcquireAsync(
        SeatHoldItem hold,
        CancellationToken ct = default);

    Task<bool> TryReleaseAsync(
        int eventId,
        int eventSeatId,
        string holdId,
        int userId,
        CancellationToken ct = default);
}

public interface IActivityLogRepository
{
    Task AddAsync(
        ActivityLogItem item,
        CancellationToken ct = default);

    Task<IReadOnlyList<ActivityLogItem>> GetByUserAsync(
        int userId,
        CancellationToken ct = default);
}
