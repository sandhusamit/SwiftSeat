using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Net.Http.Json;
using SwiftSeat.Contracts.Events;
using SwiftSeat.Web.Services;
using SwiftSeat.Web.Models;
namespace SwiftSeat.Web.Controllers;
public class EventsController(SwiftSeatApiClient api):Controller
{
    string? Token=>HttpContext.Session.GetString("jwt");
    string Escape(string? s)=>Uri.EscapeDataString(s??"");
    async Task<List<VenueDto>> Venues(){using var r=await api.SendAsync(HttpMethod.Get,"api/events/venues",token:Token);return r.IsSuccessStatusCode?await r.Content.ReadFromJsonAsync<List<VenueDto>>()??new():new();}
    [HttpGet] public async Task<IActionResult> Index(string? category,string? city,DateTime? fromUtc,bool mine=false){var path=$"api/events?category={Escape(category)}&city={Escape(city)}&mine={mine.ToString().ToLowerInvariant()}";if(fromUtc.HasValue)path+="&fromUtc="+Escape(fromUtc.Value.ToString("O"));using var r=await api.SendAsync(HttpMethod.Get,path,token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);return View(new EventIndexPage(await r.Content.ReadFromJsonAsync<List<EventDto>>()??new(),mine,category,city,fromUtc));}
    [HttpGet] public async Task<IActionResult> Detail(int id){using var r=await api.SendAsync(HttpMethod.Get,$"api/events/{id}",token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);var e=await r.Content.ReadFromJsonAsync<EventDto>();if(e==null)return NotFound();using var s=await api.SendAsync(HttpMethod.Get,$"api/events/{id}/seats",token:Token);var seats=s.IsSuccessStatusCode?await s.Content.ReadFromJsonAsync<List<SeatAvailabilityDto>>()??new():new List<SeatAvailabilityDto>();if(!s.IsSuccessStatusCode)TempData["Result"]="Seat availability temporarily unavailable.";return View(new EventDetailPage(e,seats,await Venues()));}
    [Authorize(Roles="Organizer,Admin"),HttpGet] public async Task<IActionResult> Create()=>View(await Venues());
    [Authorize(Roles="Organizer,Admin"),HttpPost] public async Task<IActionResult> Create(CreateEventRequest request){if(!ModelState.IsValid){TempData["Result"]="Invalid event";return RedirectToAction(nameof(Create));}using var r=await api.SendAsync(HttpMethod.Post,"api/events",request,Token);if(!r.IsSuccessStatusCode){TempData["Result"]=$"Create failed: {(int)r.StatusCode}";return RedirectToAction(nameof(Create));}var e=await r.Content.ReadFromJsonAsync<EventDto>();return RedirectToAction(nameof(Detail),new{id=e!.EventId});}
    [Authorize(Roles="Organizer,Admin"),HttpPost] public async Task<IActionResult> Change(int id,string operation,UpdateEventRequest request,string? status){var method=operation switch{"PUT"=>HttpMethod.Put,"PATCH"=>HttpMethod.Patch,"DELETE"=>HttpMethod.Delete,_=>HttpMethod.Head};object? body=operation=="PUT"?request:operation=="PATCH"?new EventPatch(request.Title,null,null,null,null,null,status):null;using var r=await api.SendAsync(method,$"api/events/{id}",body,Token);TempData["Result"]=$"{operation}: {(int)r.StatusCode}";return RedirectToAction(nameof(Detail),new{id});}
    [Authorize,HttpPost] public async Task<IActionResult> Head(int id){using var r=await api.SendAsync(HttpMethod.Head,$"api/events/{id}",token:Token);TempData["Result"]=$"HEAD: {(int)r.StatusCode}";return RedirectToAction(nameof(Detail),new{id});}
    [Authorize(Roles="Organizer,Admin"),HttpPost] public async Task<IActionResult> Setup(int id,SeatSetupRequest request){using var r=await api.SendAsync(HttpMethod.Post,$"api/events/{id}/seats",request,Token);TempData["Result"]=$"Seat setup: {(int)r.StatusCode}";return RedirectToAction(nameof(Detail),new{id});}
    [Authorize(Roles="Organizer,Admin"),HttpPost,RequestSizeLimit(6_000_000)] public async Task<IActionResult> Upload(int id,IFormFile file){if(file==null||file.Length>5_000_000)return BadRequest();using var r=await api.UploadAsync($"api/events/{id}/poster",file,Token);TempData["Result"]=$"Poster upload: {(int)r.StatusCode}";return RedirectToAction(nameof(Detail),new{id});}
    [HttpGet] public async Task<IActionResult> Poster(int id){using var r=await api.SendAsync(HttpMethod.Get,$"api/events/{id}/poster",token:Token);if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);return File(await r.Content.ReadAsByteArrayAsync(),r.Content.Headers.ContentType?.MediaType??"application/octet-stream");}
}
