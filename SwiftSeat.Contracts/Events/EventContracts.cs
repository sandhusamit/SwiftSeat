using System.ComponentModel.DataAnnotations;

namespace SwiftSeat.Contracts.Events;

public record EventDto(
    int EventId,
    int OrganizerId,
    int VenueId,
    string Title,
    string Description,
    string Category,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string Status,
    string? PosterKey
);

public class CreateEventRequest
{
    [Range(1, int.MaxValue)]
    public int VenueId { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
}

public class UpdateEventRequest : CreateEventRequest
{
}

public record VenueDto(
    int VenueId,
    string Name,
    string Address,
    string City,
    int Capacity
);

public record TicketCategoryDto(
    int TicketCategoryId,
    int EventId,
    string Name,
    decimal Price
);

public record EventSeatDto(
    int EventSeatId,
    int EventId,
    int TicketCategoryId,
    string SeatLabel
);
