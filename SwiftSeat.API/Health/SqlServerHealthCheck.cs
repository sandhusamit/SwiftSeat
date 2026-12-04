using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SwiftSeat.Data.Persistence;

namespace SwiftSeat.API.Health
{
    public class SqlServerHealthCheck : IHealthCheck
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public SqlServerHealthCheck(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<SwiftSeatDbContext>();

                await db.Database.ExecuteSqlRawAsync(
                    "SELECT 1",
                    cancellationToken);

                return HealthCheckResult.Healthy(
                    "SQL Server is available.");
            }
            catch (Exception)
            {
                return HealthCheckResult.Unhealthy(
                    "SQL Server is unavailable.");
            }
        }
    }
}