namespace SwiftSeat.Data.Entities;

public class TicketCategory
{
    public int TicketCategoryId { get; set; }
    public int EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public Event Event { get; set; } = null!;
    public ICollection<EventSeat> EventSeats { get; set; } = new List<EventSeat>();
}
