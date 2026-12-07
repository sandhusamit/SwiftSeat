using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Net.Http.Json;
using SwiftSeat.Contracts.Bookings;
using SwiftSeat.Contracts.Events;
using SwiftSeat.Contracts.Storage;
using SwiftSeat.Web.Services;
using SwiftSeat.Web.Models;
namespace SwiftSeat.Web.Controllers;
[Authorize]
public class BookingsController(SwiftSeatApiClient api):Controller
{
    string? Token=>HttpContext.Session.GetString("jwt");
    [HttpGet] public async Task<IActionResult> Index(){using var r=await api.SendAsync(HttpMethod.Get,"api/bookings",token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);return View(await r.Content.ReadFromJsonAsync<List<BookingDto>>()??new());}
    [HttpGet] public async Task<IActionResult> Detail(int id){using var r=await api.SendAsync(HttpMethod.Get,$"api/bookings/{id}",token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);return View(await r.Content.ReadFromJsonAsync<BookingDto>());}
    [HttpGet] public async Task<IActionResult> Rebook(int id){using var r=await api.SendAsync(HttpMethod.Get,$"api/bookings/{id}",token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);var b=await r.Content.ReadFromJsonAsync<BookingDto>();if(b==null)return NotFound();using var s=await api.SendAsync(HttpMethod.Get,$"api/events/{b.EventId}/seats",token:Token);if(!s.IsSuccessStatusCode)return StatusCode((int)s.StatusCode);return View(new RebookPage(b,await s.Content.ReadFromJsonAsync<List<SeatAvailabilityDto>>()??new()));}
    [HttpPost] public async Task<IActionResult> Hold(int eventId,List<int> seatIds,int? bookingId){using var r=await api.SendAsync(HttpMethod.Post,"api/bookings/holds",new CreateHoldRequest{EventId=eventId,EventSeatIds=seatIds},Token);if(!r.IsSuccessStatusCode){TempData["Result"]=$"Hold failed: {(int)r.StatusCode}";return bookingId.HasValue?RedirectToAction(nameof(Rebook),new{id=bookingId}):RedirectToAction("Detail","Events",new{id=eventId});}var h=await r.Content.ReadFromJsonAsync<HoldDto>();return View(new HoldPage(h!,bookingId));}
    [HttpPost] public async Task<IActionResult> Confirm(int eventId,List<int> seatIds,string holdId,int? bookingId){using var r=await api.SendAsync(bookingId.HasValue?HttpMethod.Put:HttpMethod.Post,bookingId.HasValue?$"api/bookings/{bookingId}":"api/bookings",new CreateBookingRequest{EventId=eventId,EventSeatIds=seatIds,HoldId=holdId},Token);if(!r.IsSuccessStatusCode){TempData["Result"]=$"Confirmation failed: {(int)r.StatusCode}";return RedirectToAction(nameof(Index));}var b=await r.Content.ReadFromJsonAsync<BookingDto>();return RedirectToAction(nameof(Detail),new{id=b!.BookingId});}
    [HttpPost] public async Task<IActionResult> Release(int eventId,List<int> seatIds,string holdId){var q=string.Join("&",seatIds.Select(i=>$"seatIds={i}"));using var r=await api.SendAsync(HttpMethod.Delete,$"api/bookings/holds/{Uri.EscapeDataString(holdId)}?eventId={eventId}&{q}",token:Token);TempData["Result"]=$"Release: {(int)r.StatusCode}";return RedirectToAction("Detail","Events",new{id=eventId});}
    [HttpPost] public async Task<IActionResult> Change(int id,string operation){var method=operation switch{"PATCH"=>HttpMethod.Patch,"DELETE"=>HttpMethod.Delete,"RETRY"=>HttpMethod.Post,_=>HttpMethod.Head};using var r=await api.SendAsync(method,$"api/bookings/{id}"+(operation=="RETRY"?"/retry":""),operation=="PATCH"?new{status="Cancelled"}:null,Token);TempData["Result"]=$"{operation}: {(int)r.StatusCode}";return RedirectToAction(nameof(Detail),new{id});}
    [HttpGet] public async Task<IActionResult> Ticket(int id,int ticketId){using var r=await api.SendAsync(HttpMethod.Get,$"api/bookings/{id}/tickets/{ticketId}",token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);return File(await r.Content.ReadAsByteArrayAsync(),"image/png",$"ticket-{ticketId}.png");}
}
