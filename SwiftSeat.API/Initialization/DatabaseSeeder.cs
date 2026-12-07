using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Persistence;

namespace SwiftSeat.API.Initialization;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(SwiftSeatDbContext db, string? cloudPassword = null)
    {
        await db.Database.MigrateAsync();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var hasher = new PasswordHasher<User>();

        for (int i = 1; i <= 10; i++)
        {
            var email = $"demo{i:D2}@swiftseat.example";

            var user = await db.Users
                .SingleOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                user = new User
                {
                    FullName = $"Demo User {i:D2}",
                    Email = email,
                    Role = i == 1 ? "Admin" :
                           i <= 3 ? "Organizer" : "Customer",
                    IsActive = true
                };

                user.PasswordHash =
                    hasher.HashPassword(user, cloudPassword ?? "SwiftSeatDemo!2026");

                db.Users.Add(user);
            }
            else if (cloudPassword != null)
            {
                // Reset only synthetic demo accounts in the dedicated test database.
                user.PasswordHash = hasher.HashPassword(user, cloudPassword);
            }

            var venueName = $"Demo Venue {i:D2}";

            if (!await db.Venues.AnyAsync(x => x.Name == venueName))
            {
                db.Venues.Add(new Venue
                {
                    Name = venueName,
                    Address = $"{100 + i} Community Street",
                    City = i % 2 == 0 ? "Toronto" : "Brampton",
                    Capacity = 100
                });
            }
        }

        await db.SaveChangesAsync();

        var organizer = await db.Users.SingleAsync(
            x => x.Email == "demo02@swiftseat.example");

        var customer = await db.Users.SingleAsync(
            x => x.Email == "demo04@swiftseat.example");

        string[] titles =
        {
            "College Tech Showcase",
            "Community Fundraiser",
            "Local Theatre Night",
            "Student Networking Event",
            "Charity Gala",
            "Community Music Festival",
            "Software Engineering Workshop",
            "School Talent Show",
            "Nonprofit Conference",
            "Winter Community Celebration"
        };

        for (int i = 1; i <= 10; i++)
        {
            var venueName = $"Demo Venue {i:D2}";

            var venue = await db.Venues.SingleAsync(
                x => x.Name == venueName);

            var title = $"[Demo {i:D2}] {titles[i - 1]}";

            var ev = await db.Events.SingleOrDefaultAsync(
                x => x.Title == title);

            if (ev == null)
            {
                ev = new Event
                {
                    OrganizerId = organizer.UserId,
                    VenueId = venue.VenueId,
                    Title = title,
                    Description = $"SwiftSeat demonstration event {i}.",
                    Category = i % 2 == 0 ? "Community" : "Education",
                    StartAtUtc = new DateTime(
                        2027, 1, i, 18, 0, 0, DateTimeKind.Utc),
                    EndAtUtc = new DateTime(
                        2027, 1, i, 21, 0, 0, DateTimeKind.Utc),
                    Status = "Published"
                };

                db.Events.Add(ev);
                await db.SaveChangesAsync();
            }

            ev.PosterKey = $"posters/{ev.EventId}/demo.jpg";

            var category = await db.TicketCategories
                .SingleOrDefaultAsync(x =>
                    x.EventId == ev.EventId &&
                    x.Name == "General Admission");

            if (category == null)
            {
                category = new TicketCategory
                {
                    EventId = ev.EventId,
                    Name = "General Admission",
                    Price = 20m + i * 5m
                };

                db.TicketCategories.Add(category);
                await db.SaveChangesAsync();
            }

            foreach (var label in new[] { "A1", "A2" })
            {
                if (!await db.EventSeats.AnyAsync(x =>
                    x.EventId == ev.EventId &&
                    x.SeatLabel == label))
                {
                    db.EventSeats.Add(new EventSeat
                    {
                        EventId = ev.EventId,
                        TicketCategoryId = category.TicketCategoryId,
                        SeatLabel = label
                    });
                }
            }

            await db.SaveChangesAsync();

            var seat = await db.EventSeats.SingleAsync(x =>
                x.EventId == ev.EventId &&
                x.SeatLabel == "A1");

            var ticketCode = $"SWIFTSEAT-DEMO-{i:D3}";

            var ticket = await db.Tickets.SingleOrDefaultAsync(
                x => x.TicketCode == ticketCode);

            if (ticket == null)
            {
                var booking = new Booking
                {
                    UserId = customer.UserId,
                    EventId = ev.EventId,
                    TotalAmount = category.Price,
                    Status = "Confirmed"
                };

                db.Bookings.Add(booking);
                await db.SaveChangesAsync();

                ticket = new Ticket
                {
                    BookingId = booking.BookingId,
                    EventId = ev.EventId,
                    EventSeatId = seat.EventSeatId,
                    UnitPrice = category.Price,
                    TicketCode = ticketCode,
                    Status = "Active"
                };

                db.Tickets.Add(ticket);
                await db.SaveChangesAsync();
            }

            ticket.FileKey =
                $"tickets/{ticket.BookingId}/{ticket.TicketId}.pdf";

            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        Console.WriteLine("SQL Server initialization complete.");
        Console.WriteLine($"Users: {await db.Users.CountAsync()}");
        Console.WriteLine($"Venues: {await db.Venues.CountAsync()}");
        Console.WriteLine($"Events: {await db.Events.CountAsync()}");
        Console.WriteLine($"Categories: {await db.TicketCategories.CountAsync()}");
        Console.WriteLine($"Seats: {await db.EventSeats.CountAsync()}");
        Console.WriteLine($"Bookings: {await db.Bookings.CountAsync()}");
        Console.WriteLine($"Tickets: {await db.Tickets.CountAsync()}");
    }
}
