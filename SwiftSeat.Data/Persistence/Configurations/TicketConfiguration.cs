using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Persistence.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets", table =>
        {
            table.HasCheckConstraint("CK_Tickets_UnitPrice",
                "[UnitPrice] >= 0");

            table.HasCheckConstraint("CK_Tickets_Status",
                "[Status] IN ('Active', 'Cancelled')");
        });

        builder.HasKey(x => x.TicketId);

        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.TicketCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.FileKey).HasMaxLength(512);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();

        builder.HasIndex(x => x.TicketCode).IsUnique();

        builder.HasIndex(x => x.EventSeatId)
            .IsUnique()
            .HasFilter("[Status] = 'Active'");

        builder.HasOne(x => x.Booking)
            .WithMany(x => x.Tickets)
            .HasForeignKey(x => new { x.EventId, x.BookingId })
            .HasPrincipalKey(x => new { x.EventId, x.BookingId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EventSeat)
            .WithMany(x => x.Tickets)
            .HasForeignKey(x => new { x.EventId, x.EventSeatId })
            .HasPrincipalKey(x => new { x.EventId, x.EventSeatId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Event)
            .WithMany(x => x.Tickets)
            .HasForeignKey(x => x.EventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
