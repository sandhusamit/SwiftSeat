using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SwiftSeat.Data.Persistence;
namespace SwiftSeat.API.Services;
// Serialize competing writes to the same event across API instances using SQL Server.
public static class EventLock
{
    public static async Task<IDbContextTransaction> AcquireAsync(SwiftSeatDbContext db,int eventId)
    {
        var tx=await db.Database.BeginTransactionAsync();
        try {
            var resource=$"SwiftSeat:event:{eventId}";
            await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @result int; EXEC @result = sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000; IF @result < 0 THROW 51000, 'Event lock unavailable', 1;");
            return tx;
        } catch { await tx.DisposeAsync(); throw; }
    }
}
