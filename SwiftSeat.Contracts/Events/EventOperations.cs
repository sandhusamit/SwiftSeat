using System.ComponentModel.DataAnnotations;
namespace SwiftSeat.Contracts.Events;
public record EventPatch(string? Title,string? Description,string? Category,int? VenueId,DateTime? StartAtUtc,DateTime? EndAtUtc,string? Status);
public class SeatSetupRequest
{
    [Required,MaxLength(100)] public string Name {get;set;}="General Admission";
    [Range(typeof(decimal),"0","99999999")] public decimal Price {get;set;}
    [Range(1,500)] public int Count {get;set;}
}
public record SeatAvailabilityDto(int EventSeatId,string SeatLabel,string Category,decimal Price,string Status);
