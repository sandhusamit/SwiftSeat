using QRCoder;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Persistence;
using SwiftSeat.Data.Repositories;
using SwiftSeat.Data.Storage;
using Microsoft.EntityFrameworkCore;
namespace SwiftSeat.API.Services;
public class TicketDelivery(SwiftSeatDbContext db,IFileStorage storage,IActivityLogRepository activity)
{
    public async Task<string> IssueAsync(Booking booking,Ticket ticket)
    {
        if(booking.Status!="Confirmed"||ticket.Status!="Active")throw new InvalidOperationException("Only active confirmed tickets can be issued.");
        // Deterministic key and payload make retry safe; no new SQL ticket is created.
        var key=$"tickets/{booking.BookingId}/{ticket.TicketId}.png";
        using var generator=new QRCodeGenerator();
        using var data=generator.CreateQrCode(ticket.TicketCode,QRCodeGenerator.ECCLevel.Q);
        using var qr=new PngByteQRCode(data);
        using var stream=new MemoryStream(qr.GetGraphic(10));
        await storage.SaveAsync(key,stream);
        ticket.FileKey=key;await db.SaveChangesAsync();
        await activity.AddAsync(new(booking.UserId,$"TICKET#{ticket.TicketId}","TicketIssued",ticket.TicketId.ToString(),booking.CreatedAtUtc,null));
        return key;
    }
    public Task LogAsync(Booking b)=>activity.AddAsync(new(b.UserId,$"BOOKING#{b.BookingId}#{b.Status}","Booking"+b.Status,b.BookingId.ToString(),b.CreatedAtUtc,null));
}
