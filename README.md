# SwiftSeat

SwiftSeat is a cloud-based event booking and ticket management system designed for educational institutions, charities, community organizations and independent event organizers.

## Team

| Member |
|---|
| Samit Sandhu |
| Adrian Myers |
| Dray D'Cruz |

## Technology Stack

- ASP.NET Core 10 MVC
- ASP.NET Core 10 Web API
- Entity Framework Core
- SQL Server
- DynamoDB
- Docker and Docker Compose
- xUnit
- GitHub Actions

### Planned Cloud Infrastructure

- AWS ECS Fargate
- Amazon RDS — SQL Server
- Amazon DynamoDB
- Amazon S3
- Apigee API Management

## Getting Started

### Prerequisites

- Git
- .NET 10 SDK
- Visual Studio Community
- Docker Desktop
- GitHub CLI (optional)

### Clone Repository

```powershell
git clone https://github.com/sandhusamit/SwiftSeat.git
cd SwiftSeat
```

Switch to the appropriate task or integration branch when working on an active issue.

### Configure Environment

```powershell
Copy-Item .env.example .env
```

Replace the password placeholder in `.env` with a strong local development password.

| Variable | Example |
|---|---|
| SQL_SERVER_PORT | 1433 |
| MSSQL_SA_PASSWORD | CHANGE_ME |
| MSSQL_PID | Developer |
| ACCEPT_EULA | Y |

Never commit `.env` or actual credentials.

### Start Local Environment

Ensure Docker Desktop is running.

```powershell
docker compose config --quiet
docker compose up -d --build --wait
docker compose ps -a
```

### Application Endpoints

| Service | Endpoint |
|---|---|
| MVC | http://localhost:7100 |
| API | http://localhost:7101 |
| Swagger | http://localhost:7101/swagger/index.html |
| API Liveness | http://localhost:7101/health/live |
| API Readiness | http://localhost:7101/health/ready |
| SQL Server | 127.0.0.1:1433 |
| DynamoDB Local | http://localhost:8000 |

SQL Server's host port can be changed through `.env`.

### Validate Environment

```powershell
dotnet build
dotnet test

curl.exe -i http://localhost:7101/health/live
curl.exe -i http://localhost:7101/health/ready
curl.exe -I http://localhost:7100/
```

DynamoDB Local must be running before executing integration tests.

### Stop Environment

```powershell
docker compose down
```

Named volumes preserve local database and file storage data. Do not use the `-v` option unless intentionally resetting local data.

## Solution Structure

| Project | Responsibility |
|---|---|
| SwiftSeat.Web | MVC presentation layer |
| SwiftSeat.API | REST API and application logic |
| SwiftSeat.Contracts | Shared DTOs and contracts |
| SwiftSeat.Data | Persistence and storage providers |
| SwiftSeat.Tests | Automated tests |

## Local Architecture

![Local Docker Architecture](docs/Diagrams/Local_Arch_Docker.png)

Docker Compose manages the API, MVC application, SQL Server, DynamoDB Local and DynamoDB volume initialization.

Application images contain no database engines. Database services run in separate containers.

## Development Workflow

Development follows a hierarchical branching strategy:

```text
main
└── User Story Integration
    └── Work Package Integration
        └── Task Branch
```

1. Volunteer for an issue in Ready.
2. Assign yourself and move it to In progress.
3. Create a task branch from its immediate parent integration branch.
4. Implement the assigned requirements.
5. Validate acceptance criteria.
6. Update documentation and evidence.
7. Commit and push the task branch.
8. Create a pull request targeting the immediate parent.
9. Move the issue to In review.
10. Await technical lead approval.

Never push directly to main or integration branches.

## Troubleshooting

| Problem | Resolution |
|---|---|
| Docker daemon unavailable | Start Docker Desktop |
| SQL Server unhealthy | Verify password, port and container logs |
| API readiness returns 503 | Verify SQL Server availability and connection configuration |
| Native SQL connection fails | Use tcp:127.0.0.1 with the configured host port |
| DynamoDB permission errors | Verify the initialization container exited successfully |
| MVC unavailable | Verify the web container is running |
| Port already occupied | Stop the conflicting application or adjust the host port |

Inspect service logs using:

```powershell
docker compose logs --tail 50 api
docker compose logs --tail 50 web
docker compose logs --tail 50 sqlserver
docker compose logs --tail 50 dynamodb
```

## Documentation

- [Local Test Bed](docs/MD/Local-TestBed.md)
- [Local Architecture](docs/MD/local-architecture.md)
- [SQL Server Configuration](docs/MD/Local-SQLServer.md)
- [Local Storage](docs/MD/LocalStorage.md)
- [Database Health](docs/MD/DatabaseHealth.md)
- [GitHub Project Board](https://github.com/users/sandhusamit/projects/5)
- [GitHub Issues](https://github.com/sandhusamit/SwiftSeat/issues)

## Current Status

The local development environment includes containerized application services, SQL Server connectivity, DynamoDB Local, persistent filesystem storage and API health endpoints.

Local infrastructure validation completed on December 4, 2026, with three automated tests passing. Application functionality and cloud deployment remain under development.


## Validation Evidence

- [US02 Local Environment Validation](docs/Evidence/US02/LocalEnvironmentValidation.png)
## Data Model and Storage

- [US03 Design Specification](docs/MD/US03-DataModelSpecification.md)
- [US03 Implementation](docs/MD/US03-Implementation.md)
- [Entity Relationship Diagram](docs/Diagrams/US03/ERD_US03_V2.png)

### Initialize Development Data

    docker compose run --rm --no-deps api --seed
