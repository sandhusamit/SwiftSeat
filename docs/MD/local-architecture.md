\# SwiftSeat — Local Development Architecture



\*\*User Story:\*\* US02 (#12)

\*\*Milestone:\*\* M1 — Foundation



\## 1. Technology Stack



\- .NET 10

\- ASP.NET Core Web API (Controllers)

\- ASP.NET Core MVC

\- Entity Framework Core 10.x

\- SQL Server

\- DynamoDB Local

\- LocalStack (S3)

\- Docker and Docker Compose



\## 2. Solution Structure



| Project | References | Responsibility |

|---|---|---|

| SwiftSeat.API | Data, Contracts | REST endpoints and business logic |

| SwiftSeat.Web | Contracts | MVC presentation layer |

| SwiftSeat.Data | None | Persistence and database access |

| SwiftSeat.Contracts | None | Shared DTOs |



\## 3. Local Component Diagram



```mermaid

flowchart TD

&#x20;   Browser --> Web

&#x20;   Web -->|HTTP REST| API

&#x20;   Web -.-> Contracts

&#x20;   API -.-> Contracts

&#x20;   API -.-> Data

&#x20;   Data --> SQLServer

&#x20;   Data --> DynamoDB

&#x20;   Data --> LocalStack

```



\## 4. Network Configuration



| Service | Compose Name | Host Port | Container Port |

|---|---|---|---|

| API | api | 8080 | 8080 |

| MVC | web | 8081 | 8080 |

| SQL Server | sqlserver | 1433 | 1433 |

| DynamoDB | dynamodb | 8000 | 8000 |

| LocalStack | localstack | 4566 | 4566 |



Containers communicate using Docker Compose service names.



\## 5. Configuration Keys



\- ConnectionStrings:DefaultConnection

\- Api:BaseUrl

\- AWS:Region

\- AWS:DynamoDB:ServiceURL

\- AWS:S3:ServiceURL

\- AWS:S3:BucketName



\## 6. Configuration and Secrets



\- appsettings.json: Non-sensitive shared defaults.

\- appsettings.Development.json: Local development settings.

\- .env: Local secrets; excluded from Git.

\- .env.example: Shared configuration template.

\- compose.yaml: Local container orchestration.

\- No production credentials committed to the repository.



\## 7. Implementation Responsibilities



\- Technical Lead: Solution architecture and acceptance.

\- Infrastructure Engineer: Database and storage configuration.

\- DevOps Engineer: Containerization and orchestration.

\- Integration and QA Engineer: Application communication and validation.



\## 8. Acceptance Criteria



\- Solution builds successfully from the repository root.

\- No circular project references.

\- All local infrastructure services start successfully.

\- API health endpoint responds.

\- MVC communicates with the API.

\- Both application Docker images build.

\- A second developer can clone and run the complete environment.

\- CI checks pass.

