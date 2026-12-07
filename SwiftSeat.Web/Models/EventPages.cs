using SwiftSeat.Contracts.Events;
namespace SwiftSeat.Web.Models;
public record EventIndexPage(List<EventDto> Events,bool Mine,string? Category,string? City,DateTime? FromUtc);
public record EventDetailPage(EventDto Event,List<SeatAvailabilityDto> Seats,List<VenueDto> Venues);
