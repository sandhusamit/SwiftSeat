using Microsoft.EntityFrameworkCore;

namespace SwiftSeat.Data.Persistence
{
    public class SwiftSeatDbContext : DbContext
    {
        public SwiftSeatDbContext(
            DbContextOptions<SwiftSeatDbContext> options)
            : base(options)
        {
        }
    }
}