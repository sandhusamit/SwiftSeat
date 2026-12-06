using System.ComponentModel.DataAnnotations;

namespace SwiftSeat.Contracts.Bookings;

public record TicketDto(
    int TicketId,
    int BookingId,
    int EventSeatId,
    int EventId,
    decimal UnitPrice,
    string TicketCode,
    string? FileKey,
    string Status
);

public record BookingDto(
    int BookingId,
    int UserId,
    int EventId,
    decimal TotalAmount,
    string Status,
    DateTime CreatedAtUtc,
    IReadOnlyList<TicketDto> Tickets
);

public class CreateBookingRequest
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, MinLength(1)]
    public List<int> EventSeatIds { get; set; } = new();

    [Required]
    public string HoldId { get; set; } = string.Empty;
}

public class UpdateBookingRequest
{
    [Required, MinLength(1)]
    public List<int> EventSeatIds { get; set; } = new();

    [Required]
    public string HoldId { get; set; } = string.Empty;
}
