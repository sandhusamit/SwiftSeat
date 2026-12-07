using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SwiftSeat.Contracts.Bookings;
using SwiftSeat.Contracts.Storage;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Persistence;
using SwiftSeat.Data.Repositories;
using SwiftSeat.Data.Storage;
using SwiftSeat.API.Services;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
namespace SwiftSeat.API.Controllers;
[ApiController,Authorize,Route("api/bookings")]
public class BookingsController(SwiftSeatDbContext db,IBookingRepository repo,ISeatHoldRepository holds,ISeatInventoryRepository inventory,TicketDelivery delivery,IFileStorage storage,ILogger<BookingsController> logger):ControllerBase
{
    int UserId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    bool Own(Booking b)=>User.IsInRole("Admin")||b.UserId==UserId;
    static long Now()=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    static bool ValidIds(List<int>? ids)=>ids!=null&&ids.Count is >=1 and <=10&&ids.All(i=>i>0)&&ids.Distinct().Count()==ids.Count;
    static BookingDto Dto(Booking b)=>new(b.BookingId,b.UserId,b.EventId,b.TotalAmount,b.Status,b.CreatedAtUtc,b.Tickets.Select(t=>new TicketDto(t.TicketId,t.BookingId,t.EventSeatId,t.EventId,t.UnitPrice,t.TicketCode,t.FileKey,t.Status)).ToList());
    static string Code(int user,int e,int s,string hold)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{user}:{e}:{s}:{hold}")));
    [HttpGet] public async Task<IActionResult> All()=>Ok((User.IsInRole("Admin")?await repo.GetAllAsync():await repo.GetByUserAsync(UserId)).Select(Dto));
    [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id){var b=await repo.GetWithTicketsAsync(id);return b==null?NotFound():!Own(b)?Forbid():Ok(Dto(b));}
    [HttpHead("{id:int}")] public async Task<IActionResult> Head(int id){var b=await repo.GetWithTicketsAsync(id);return b==null?NotFound():!Own(b)?Forbid():Ok();}
    [HttpPost("holds")] public async Task<IActionResult> Hold(CreateHoldRequest r){if(!ValidIds(r.EventSeatIds))return BadRequest("Select 1–10 distinct seats");await using var tx=await EventLock.AcquireAsync(db,r.EventId);var e=await db.Events.FindAsync(r.EventId);if(e==null||e.Status!="Published"||e.EndAtUtc<=DateTime.UtcNow)return Conflict("Event not bookable");if(await db.EventSeats.CountAsync(s=>s.EventId==r.EventId&&r.EventSeatIds.Contains(s.EventSeatId))!=r.EventSeatIds.Count)return BadRequest("Unknown seat");if(await db.Tickets.AnyAsync(t=>r.EventSeatIds.Contains(t.EventSeatId)&&t.Status=="Active"))return Conflict("Already booked");var holdId=Guid.NewGuid().ToString("N");var expires=Now()+300;var acquired=new List<int>();try{foreach(var seat in r.EventSeatIds.OrderBy(x=>x)){if(!await holds.TryAcquireAsync(new(r.EventId,seat,holdId,UserId,expires))){await Release(r.EventId,acquired,holdId,UserId);return Conflict("Seat already held");}acquired.Add(seat);}await tx.CommitAsync();return Ok(new HoldDto(holdId,r.EventId,r.EventSeatIds,expires));}catch{await Release(r.EventId,acquired,holdId,UserId);throw;}}
    async Task Release(int e,IEnumerable<int> ids,string hold,int user){foreach(var id in ids){try{await holds.TryReleaseAsync(e,id,hold,user);}catch(Exception ex){logger.LogWarning("Hold release deferred: {Type}",ex.GetType().Name);}}}
    [HttpDelete("holds/{holdId}")] public async Task<IActionResult> ReleaseHold(string holdId,[FromQuery]int eventId,[FromQuery]int[] seatIds){await using var tx=await EventLock.AcquireAsync(db,eventId);await Release(eventId,seatIds,holdId,UserId);await tx.CommitAsync();return NoContent();}
    [HttpPost] public Task<IActionResult> Create(CreateBookingRequest r)=>Confirm(r.EventId,r.EventSeatIds,r.HoldId,null);
    [HttpPut("{id:int}")] public async Task<IActionResult> Put(int id,UpdateBookingRequest r){var b=await db.Bookings.AsNoTracking().SingleOrDefaultAsync(b=>b.BookingId==id);if(b==null)return NotFound();if(!Own(b)||b.UserId!=UserId)return Forbid();return await Confirm(b.EventId,r.EventSeatIds,r.HoldId,id);}
    public record BookingPatch(string? Status);
    [HttpPatch("{id:int}")] public async Task<IActionResult> Patch(int id,BookingPatch r){if(r.Status!="Cancelled")return BadRequest("PATCH supports cancellation; use PUT to replace seats");return await Cancel(id);}
    [HttpDelete("{id:int}")] public Task<IActionResult> Delete(int id)=>Cancel(id);
    async Task<IActionResult> Confirm(int eventId,List<int> ids,string holdId,int? bookingId)
    {
        if(!ValidIds(ids)||string.IsNullOrWhiteSpace(holdId)||holdId.Length>100)return BadRequest("Invalid hold or seat selection");
        await using var tx=await EventLock.AcquireAsync(db,eventId);
        var codes=ids.Select(s=>Code(UserId,eventId,s,holdId)).ToList();
        var prior=await db.Tickets.Where(t=>codes.Contains(t.TicketCode)).ToListAsync();
        if(prior.Count>0){if(prior.Count!=ids.Count||prior.Select(t=>t.BookingId).Distinct().Count()!=1||prior.Any(t=>t.Status!="Active")||(bookingId.HasValue&&prior[0].BookingId!=bookingId))return Conflict("Hold already consumed");var previous=await repo.GetWithTicketsAsync(prior[0].BookingId);if(previous==null||previous.UserId!=UserId||previous.Status!="Confirmed"||previous.Tickets.Count(t=>t.Status=="Active")!=ids.Count)return Conflict("Hold already consumed");await tx.CommitAsync();await Release(eventId,ids,holdId,UserId);await Reconcile(eventId,ids);await Deliver(previous);return Ok(Dto(previous));}
        var e=await db.Events.FindAsync(eventId);if(e==null||e.Status!="Published"||e.EndAtUtc<=DateTime.UtcNow)return Conflict("Event not bookable");
        var seats=await db.EventSeats.Include(s=>s.TicketCategory).Where(s=>s.EventId==eventId&&ids.Contains(s.EventSeatId)).ToListAsync();if(seats.Count!=ids.Count)return BadRequest("Unknown seat");
        foreach(var id in ids){var h=await holds.GetAsync(eventId,id);if(h==null||h.HoldId!=holdId||h.HeldByUserId!=UserId||h.ExpiresAt<=Now())return Conflict("Hold expired or not owned");}
        if(await db.Tickets.AnyAsync(t=>ids.Contains(t.EventSeatId)&&t.Status=="Active"))return Conflict("Seat already booked");
        Booking b;var oldSeats=new List<int>();
        if(bookingId.HasValue){var existing=await repo.GetWithTicketsAsync(bookingId.Value);if(existing==null)return NotFound();if(existing.UserId!=UserId)return Forbid();if(existing.Status!="Confirmed")return Conflict("Booking is closed");b=existing;foreach(var t in b.Tickets.Where(t=>t.Status=="Active")){oldSeats.Add(t.EventSeatId);t.Status="Cancelled";}await db.SaveChangesAsync();}
        else{b=new Booking{UserId=UserId,EventId=eventId};await repo.AddAsync(b);}
        b.Status="Confirmed";b.TotalAmount=seats.Sum(s=>s.TicketCategory.Price);
        foreach(var s in seats)b.Tickets.Add(new Ticket{EventId=eventId,EventSeatId=s.EventSeatId,UnitPrice=s.TicketCategory.Price,TicketCode=Code(UserId,eventId,s.EventSeatId,holdId),Status="Active"});
        try{await db.SaveChangesAsync();await tx.CommitAsync();}catch(DbUpdateException){await tx.RollbackAsync();await Release(eventId,ids,holdId,UserId);return Conflict("Seat confirmation conflict");}
        await Release(eventId,ids,holdId,UserId);
        await Reconcile(eventId,ids.Concat(oldSeats));await Deliver(b);
        return bookingId.HasValue?Ok(Dto(b)):CreatedAtAction(nameof(Get),new{id=b.BookingId},Dto(b));
    }
    async Task<IActionResult> Cancel(int id){var initial=await db.Bookings.AsNoTracking().SingleOrDefaultAsync(b=>b.BookingId==id);if(initial==null)return NotFound();if(!Own(initial))return Forbid();await using var tx=await EventLock.AcquireAsync(db,initial.EventId);var b=await repo.GetWithTicketsAsync(id);if(b==null)return NotFound();if(!Own(b))return Forbid();b.Status="Cancelled";foreach(var t in b.Tickets)t.Status="Cancelled";await repo.SaveChangesAsync();await tx.CommitAsync();await Reconcile(b.EventId,b.Tickets.Select(t=>t.EventSeatId));try{await delivery.LogAsync(b);}catch(Exception ex){logger.LogWarning("Cancellation activity deferred: {Type}",ex.GetType().Name);}return NoContent();}
    // SQL is the authority. Inventory is a retryable projection, not an allocation lock.
    async Task Reconcile(int eventId,IEnumerable<int> ids){try{await using var tx=await EventLock.AcquireAsync(db,eventId);foreach(var s in ids.Distinct()){var t=await db.Tickets.AsNoTracking().SingleOrDefaultAsync(t=>t.EventSeatId==s&&t.Status=="Active");await inventory.SaveAsync(new(eventId,s,t==null?"Available":"Booked",t?.BookingId,DateTime.UtcNow));}await tx.CommitAsync();}catch(Exception ex){logger.LogWarning("Inventory reconciliation deferred: {Type}",ex.GetType().Name);}}
    async Task Deliver(Booking b){try{await delivery.LogAsync(b);foreach(var t in b.Tickets.Where(t=>t.Status=="Active"))await delivery.IssueAsync(b,t);}catch(Exception ex){logger.LogWarning("Ticket delivery deferred: {Type}",ex.GetType().Name);}}
    [HttpPost("{id:int}/retry")] public async Task<IActionResult> Retry(int id){var b=await repo.GetWithTicketsAsync(id);if(b==null)return NotFound();if(!Own(b))return Forbid();await Reconcile(b.EventId,b.Tickets.Select(t=>t.EventSeatId));try{await delivery.LogAsync(b);if(b.Status=="Confirmed")foreach(var t in b.Tickets.Where(t=>t.Status=="Active"))await delivery.IssueAsync(b,t);}catch(Exception ex){logger.LogWarning("Delivery retry deferred: {Type}",ex.GetType().Name);return StatusCode(503,"Retry later");}return Ok(Dto(b));}
    [HttpGet("{id:int}/tickets/{ticketId:int}")] public async Task<IActionResult> TicketFile(int id,int ticketId){var b=await repo.GetWithTicketsAsync(id);if(b==null)return NotFound();if(!Own(b))return Forbid();var t=b.Tickets.SingleOrDefault(t=>t.TicketId==ticketId&&t.Status=="Active");if(b.Status!="Confirmed"||t==null)return NotFound();try{var key=$"tickets/{id}/{ticketId}.png";if(t.FileKey!=key||!await storage.ExistsAsync(key))key=await delivery.IssueAsync(b,t);return File(await storage.ReadAsync(key),"image/png",$"ticket-{ticketId}.png");}catch(Exception ex){logger.LogWarning("Ticket read deferred: {Type}",ex.GetType().Name);return StatusCode(503,"Retry later");}}
}
