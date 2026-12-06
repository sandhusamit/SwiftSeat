namespace SwiftSeat.Data.Entities;

public class Ticket
{
    public int TicketId { get; set; }
    public int BookingId { get; set; }
    public int EventSeatId { get; set; }
    public int EventId { get; set; }
    public decimal UnitPrice { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public string? FileKey { get; set; }
    public string Status { get; set; } = "Active";

    public Booking Booking { get; set; } = null!;
    public EventSeat EventSeat { get; set; } = null!;
    public Event Event { get; set; } = null!;
}
