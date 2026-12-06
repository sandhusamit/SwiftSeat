using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Persistence.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events", table =>
        {
            table.HasCheckConstraint("CK_Events_Dates",
                "[EndAtUtc] > [StartAtUtc]");

            table.HasCheckConstraint("CK_Events_Status",
                "[Status] IN ('Draft', 'Published', 'Cancelled', 'Completed')");
        });

        builder.HasKey(x => x.EventId);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PosterKey).HasMaxLength(512);
        builder.Property(x => x.StartAtUtc).HasColumnType("datetime2");
        builder.Property(x => x.EndAtUtc).HasColumnType("datetime2");

        builder.HasOne(x => x.Organizer)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Venue)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.Status, x.StartAtUtc });
        builder.HasIndex(x => x.Category);
    }
}
