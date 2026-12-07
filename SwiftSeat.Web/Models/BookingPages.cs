using SwiftSeat.Contracts.Bookings;
using SwiftSeat.Contracts.Events;
using SwiftSeat.Contracts.Storage;
namespace SwiftSeat.Web.Models;
public record HoldPage(HoldDto Hold,int? BookingId);
public record RebookPage(BookingDto Booking,List<SeatAvailabilityDto> Seats);
