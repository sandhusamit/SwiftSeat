using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Persistence.Configurations;

public class EventSeatConfiguration : IEntityTypeConfiguration<EventSeat>
{
    public void Configure(EntityTypeBuilder<EventSeat> builder)
    {
        builder.ToTable("EventSeats");

        builder.HasKey(x => x.EventSeatId);

        builder.HasAlternateKey(x => new
        {
            x.EventId,
            x.EventSeatId
        });

        builder.Property(x => x.SeatLabel).HasMaxLength(30).IsRequired();

        builder.HasIndex(x => new { x.EventId, x.SeatLabel }).IsUnique();

        builder.HasOne(x => x.Event)
            .WithMany(x => x.EventSeats)
            .HasForeignKey(x => x.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TicketCategory)
            .WithMany(x => x.EventSeats)
            .HasForeignKey(x => new { x.EventId, x.TicketCategoryId })
            .HasPrincipalKey(x => new { x.EventId, x.TicketCategoryId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
