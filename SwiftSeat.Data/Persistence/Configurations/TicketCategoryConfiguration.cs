using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwiftSeat.Data.Entities;

namespace SwiftSeat.Data.Persistence.Configurations;

public class TicketCategoryConfiguration : IEntityTypeConfiguration<TicketCategory>
{
    public void Configure(EntityTypeBuilder<TicketCategory> builder)
    {
        builder.ToTable("TicketCategories", table =>
        {
            table.HasCheckConstraint("CK_TicketCategories_Price", "[Price] >= 0");
        });

        builder.HasKey(x => x.TicketCategoryId);

        builder.HasAlternateKey(x => new
        {
            x.EventId,
            x.TicketCategoryId
        });

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Price).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.EventId, x.Name }).IsUnique();

        builder.HasOne(x => x.Event)
            .WithMany(x => x.TicketCategories)
            .HasForeignKey(x => x.EventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
