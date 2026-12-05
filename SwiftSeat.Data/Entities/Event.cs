namespace SwiftSeat.Data.Entities;

public class Event
{
    public int EventId { get; set; }
    public int OrganizerId { get; set; }
    public int VenueId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public string Status { get; set; } = "Draft";
    public string? PosterKey { get; set; }

    public User Organizer { get; set; } = null!;
    public Venue Venue { get; set; } = null!;
    public ICollection<TicketCategory> TicketCategories { get; set; } = new List<TicketCategory>();
    public ICollection<EventSeat> EventSeats { get; set; } = new List<EventSeat>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
