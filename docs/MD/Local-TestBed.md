# SwiftSeat — Initial Local Test Bed

## 1. Purpose

Provide a reproducible containerized environment for development and initial application validation.

## 2. Prerequisites

- Git
- .NET 10 SDK
- Docker Desktop
- PowerShell
- GitHub CLI (for project management scripts)

## 3. Infrastructure

| Component | Container | Host Port |
|---|---|---|
| ASP.NET Core Web API | swiftseat-api | 7101 |
| ASP.NET Core MVC | swiftseat-web | 7100 |
| Docker Network | swiftseat_default | N/A |

## 4. Starting the Environment

From the repository root:

```powershell
docker compose up --build -d
```

## 5. Validating the Environment

```powershell
docker compose ps

. .\docs\Scripts\Test-TestBed.ps1
Test-TestBed
```

Expected result: both application endpoints return HTTP 200.

## 6. Application Endpoints

- MVC: http://localhost:7100
- API: http://localhost:7101/weatherforecast
- Internal API address: http://api:8080/

## 7. Stopping the Environment

```powershell
docker compose down
```

## 8. Initial Validation Results

Validation date: November 30, 2026.

| Test | Result |
|---|---|
| API image build | PASS |
| MVC image build | PASS |
| Docker network creation | PASS |
| API container startup | PASS |
| MVC container startup | PASS |
| API HTTP smoke test | PASS |
| MVC HTTP smoke test | PASS |

## 9. Current Limitations

This initial test bed validates container startup and independent HTTP endpoint availability.

Database connectivity, MVC-to-API integration, AWS resources and automated integration testing will be implemented in subsequent user stories.


## Local Test Harness — US02.10

### Automated Testing

The SwiftSeat.Tests project contains automated tests for Swagger availability, DynamoDB Local read/write operations and local filesystem storage.

Run from the solution root:

```powershell
dotnet test
```

### Smoke Testing

```powershell
. .\docs\Scripts\Test-TestBed.ps1

Test-TestBed -Mode Docker

Test-TestBed -Mode Native
```

Both configurations validate MVC availability, MVC-to-API communication, API liveness, SQL Server readiness and Swagger availability.

### Postman

Shared Postman collections and environment configurations are available under `docs/Postman`.

### Continuous Integration

The GitHub Actions workflow is defined in `.github/workflows/ci.yml`. It restores dependencies, builds the solution, starts DynamoDB Local, executes automated tests and publishes test results.

### Validation Results

| Test | Result |
|---|---|
| Automated xUnit tests | 3/3 passed |
| Docker smoke tests | 5/5 passed |
| Native HTTPS smoke tests | 5/5 passed |
| Build errors | 0 |
| Analyzer warnings | 5 |

### Evidence

- `docs/Evidence/US02/DockerSmokeTests.png`
- `docs/Evidence/US02/NativeSmokeTests.png`

### Known Limitations

Five non-blocking xUnit cancellation-token analyzer warnings remain. Smoke tests currently validate infrastructure readiness rather than business functionality.