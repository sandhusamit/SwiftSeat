using System.Text;
using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Persistence;
using SwiftSeat.Data.Storage;

namespace SwiftSeat.API.Initialization;

public static class FileStorageSeeder
{
    private static byte[] CreatePdf(string message)
    {
        message = message.Replace("\\", "\\\\")
            .Replace("(", "\\(").Replace(")", "\\)");

        var stream = $"BT /F1 18 Tf 50 750 Td ({message}) Tj ET";

        string[] objects =
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}\nendstream"
        };

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };

        for (int i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        int xref = pdf.Length;

        pdf.Append($"xref\n0 {offsets.Count}\n");
        pdf.Append("0000000000 65535 f \n");

        foreach (var offset in offsets.Skip(1))
            pdf.Append($"{offset:D10} 00000 n \n");

        pdf.Append(
            $"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\n" +
            $"startxref\n{xref}\n%%EOF\n");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    public static async Task SeedAsync(
        IFileStorage storage,
        SwiftSeatDbContext db)
    {
        var poster = Convert.FromBase64String(
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAAQABADASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDh6KKK+iPEP//Z");

        var events = await db.Events
            .Where(x => x.Title.StartsWith("[Demo "))
            .ToListAsync();

        var tickets = await db.Tickets
            .Where(x => x.TicketCode.StartsWith("SWIFTSEAT-DEMO-"))
            .ToListAsync();

        foreach (var ev in events)
        {
            if (ev.PosterKey == null)
                continue;

            if (!await storage.ExistsAsync(ev.PosterKey))
            {
                using var content = new MemoryStream(poster);
                await storage.SaveAsync(ev.PosterKey, content);
            }

            using var verification =
                await storage.ReadAsync(ev.PosterKey);
        }

        foreach (var ticket in tickets)
        {
            if (ticket.FileKey == null)
                continue;

            if (!await storage.ExistsAsync(ticket.FileKey))
            {
                using var content = new MemoryStream(
                    CreatePdf($"SwiftSeat Ticket: {ticket.TicketCode}"));

                await storage.SaveAsync(ticket.FileKey, content);
            }

            using var verification =
                await storage.ReadAsync(ticket.FileKey);
        }

        Console.WriteLine($"Poster fixtures: {events.Count}");
        Console.WriteLine($"Ticket fixtures: {tickets.Count}");
        Console.WriteLine("File storage initialization complete.");
    }
}
