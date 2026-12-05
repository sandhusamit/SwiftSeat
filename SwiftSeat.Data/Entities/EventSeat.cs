namespace SwiftSeat.Data.Entities;

public class EventSeat
{
    public int EventSeatId { get; set; }
    public int EventId { get; set; }
    public int TicketCategoryId { get; set; }
    public string SeatLabel { get; set; } = string.Empty;

    public Event Event { get; set; } = null!;
    public TicketCategory TicketCategory { get; set; } = null!;
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
