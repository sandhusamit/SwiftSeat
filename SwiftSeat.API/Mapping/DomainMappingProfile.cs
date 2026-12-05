using AutoMapper;
using SwiftSeat.Data.Entities;
using SwiftSeat.Contracts.Users;
using SwiftSeat.Contracts.Events;
using SwiftSeat.Contracts.Bookings;

namespace SwiftSeat.API.Mapping;

public class DomainMappingProfile : Profile
{
    public DomainMappingProfile()
    {
        CreateMap<User, UserDto>();
        CreateMap<Event, EventDto>();
        CreateMap<Venue, VenueDto>();
        CreateMap<TicketCategory, TicketCategoryDto>();
        CreateMap<EventSeat, EventSeatDto>();
        CreateMap<Ticket, TicketDto>();
        CreateMap<Booking, BookingDto>();
    }
}
