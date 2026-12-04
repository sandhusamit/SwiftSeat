# SwiftSeat — Database Connectivity and Health

## Implementation

- Scoped `SwiftSeatDbContext` using EF Core SQL Server.
- Native connection through `tcp:127.0.0.1,1433`.
- Container connection through `sqlserver,1433`.
- Native credentials stored in ASP.NET User Secrets.
- Container credentials supplied through environment variables.
- SQL Server startup dependency configured in Docker Compose.

## Health Endpoints

| Endpoint | Purpose |
|---|---|
| `/health/live` | API availability |
| `/health/ready` | SQL Server availability using SELECT 1 |

## Validation Results

- API startup: Passed
- Docker SQL Server connectivity: Passed
- Native SQL Server connectivity: Passed
- Database failure detection: Passed
- Automatic database recovery: Passed
- Credential protection in HTTP responses: Passed

## Current Limitations

The connection temporarily targets the master database. The application database, entities and migrations will be implemented during US03. Readiness currently checks SQL Server only. Local development uses SA credentials and trusts the SQL Server certificate; production configuration must replace these settings.