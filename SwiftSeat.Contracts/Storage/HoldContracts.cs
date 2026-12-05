using System.ComponentModel.DataAnnotations;

namespace SwiftSeat.Contracts.Storage;

public class CreateHoldRequest
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, MinLength(1)]
    public List<int> EventSeatIds { get; set; } = new();
}

public record HoldDto(
    string HoldId,
    int EventId,
    IReadOnlyList<int> EventSeatIds,
    long ExpiresAt
);
