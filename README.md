# SwiftSeat

COMP306 — Cloud Computing | Centennial College | Fall 2026

SwiftSeat is a cloud-based event booking and ticket management system built using ASP.NET Core and AWS.

## Team

| Member | Development Branch |
|---|---|
| Samit Sandhu | `sam` |
| Adrian Myers | `adrian` |
| Dray D'Cruz | `dray` |

## Technology Stack

- ASP.NET Core 10 MVC
- ASP.NET Core 10 Web API
- Docker and Docker Compose
- AWS ECS Fargate
- Amazon RDS — SQL Server
- Amazon DynamoDB
- Amazon S3
- Apigee API Management

## Getting Started

### Prerequisites

- Git
- Visual Studio with .NET 10 SDK
- Docker Desktop
- GitHub CLI (optional)

### Clone the Repository

```powershell
git clone https://github.com/sandhusamit/SwiftSeat.git
cd SwiftSeat
```

Switch to your assigned branch:

```powershell
git switch adrian
```

Replace `adrian` with your assigned branch name.

### Start the Test Bed

Ensure Docker Desktop is running.

```powershell
docker compose up --build -d
```

### Application Endpoints

| Application | URL |
|---|---|
| MVC | http://localhost:7100 |
| API | http://localhost:7101/weatherforecast |

### Run Smoke Tests

```powershell
. .\docs\Scripts\Test-TestBed.ps1
Test-TestBed
```

### Stop the Test Bed

```powershell
docker compose down
```

## Solution Structure

| Project | Responsibility |
|---|---|
| SwiftSeat.Web | MVC presentation layer |
| SwiftSeat.API | REST API and application logic |
| SwiftSeat.Contracts | Shared DTOs and contracts |
| SwiftSeat.Data | Data persistence and access |

## Development Workflow

1. Volunteer for an issue from the Ready column.
2. Assign yourself to the issue.
3. Move the issue to In progress.
4. Synchronize your development branch with main.
5. Implement the assigned requirements.
6. Validate against the acceptance criteria.
7. Update relevant documentation.
8. Commit and push to your assigned branch.
9. Create a pull request targeting main.
10. Move the issue to In review.
11. Await integration testing and approval from Samit.

### Synchronizing Your Branch

```powershell
git fetch origin
git merge origin/main
```

### Committing Changes

Reference the actual GitHub issue number in every relevant commit.

```powershell
git add .
git commit -m "Implement assigned functionality (#25)"
git push
```

## Development Rules

- Never push directly to main.
- Only develop on your assigned branch.
- Only work on assigned issues.
- Do not commit credentials or secrets.
- Do not submit unfinished functionality for integration.
- Synchronize regularly with main.
- All changes to main require a pull request.

## Project Resources

- [GitHub Project Board](https://github.com/users/sandhusamit/projects/5)
- [GitHub Issues](https://github.com/sandhusamit/SwiftSeat/issues)
- [Local Test Bed Documentation](docs/MD/Local-TestBed.md)

## Current Status

Initial repository, project workflow and containerized test bed established. Application functionality is under development.