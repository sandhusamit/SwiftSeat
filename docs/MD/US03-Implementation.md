# US03 — Data Model and Shared Contracts

## 1. Overview

US03 establishes the persistence layer, shared contracts,
mapping configuration and development data required by
subsequent SwiftSeat features.

## 2. Architecture and Diagrams

- [Entity Relationship Diagram](../Diagrams/US03/ERD_US03_V2.png)
- [Class Diagram](../Diagrams/US03/Class_structure_US03.png)
- [Local Architecture](../Diagrams/US03/Local_Arch_V2.png)
- [Storage Architecture](../Diagrams/StorageArch_V1.svg)
- [Approved Design Specification](US03-DataModelSpecification.md)

## 3. Relational Database

Database: SwiftSeatDb
Engine: SQL Server 2022
ORM: Entity Framework Core

| Entity | Seed Records |
|---|---:|
| Users | 10 |
| Venues | 10 |
| Events | 10 |
| TicketCategories | 10 |
| EventSeats | 20 |
| Bookings | 10 |
| Tickets | 10 |
| Total | 80 |

### Database Integrity

- Primary and foreign key constraints
- Composite foreign keys for event consistency
- Unique email addresses
- Unique seat labels within events
- Filtered unique index for active seat allocations
- Nonnegative monetary values
- Decimal monetary precision
- UTC timestamps
- Logical cancellation and deactivation

### Migration Ownership

Migrations are maintained in SwiftSeat.Data/Migrations.
SwiftSeat.API acts as the EF Core startup project.

## 4. DynamoDB

| Table | Partition Key | Sort Key |
|---|---|---|
| SeatInventory | EventId | EventSeatId |
| SeatHolds | EventId | EventSeatId |
| ActivityLogs | UserId | ActivityKey |

SeatHolds uses ExpiresAt as its TTL attribute.

SQL Server remains the authoritative source for confirmed
seat allocations. DynamoDB supports inventory, temporary
holds and activity tracking.

## 5. File Storage

The IFileStorage abstraction separates application logic
from the underlying storage provider.

Local development uses persistent Docker file storage.
Production S3 integration will be implemented separately.

Object key conventions:

- posters/{eventId}/{fileId}.jpg
- tickets/{bookingId}/{ticketId}.pdf

Development initialization creates ten poster fixtures
and ten ticket fixtures.

## 6. Shared Contracts

SwiftSeat.Contracts contains request and response models for:

- Users
- Events
- Bookings
- Authentication
- Seat holds
- Venues
- Ticket categories
- Event seats
- Tickets

AutoMapper maps domain entities to response DTOs.
Request-to-entity mapping is controlled by application services
to protect server-managed properties.

Password hashes are excluded from user response DTOs.

## 7. Repository Contracts

Relational interfaces:

- IRepository<T>
- IUserRepository
- IEventRepository
- IBookingRepository

DynamoDB interfaces:

- ISeatInventoryRepository
- ISeatHoldRepository
- IActivityLogRepository

Concrete repository implementations will be introduced
during their respective feature stories.

## 8. Development Initialization

Start the local infrastructure:

    docker compose up -d --build

Initialize development storage:

    docker compose run --rm --no-deps api --seed

The initializer applies migrations, inserts demo records,
creates DynamoDB tables and generates file fixtures.

Initialization is explicitly restricted to Development
with local storage providers.

## 9. Validation

    dotnet build
    dotnet test
    .\docs\Scripts\Test-TestBed.ps1 -Mode Docker

Database validation script:

[Validate-US03-Schema.sql](../Scripts/SQL/Validate-US03-Schema.sql)

Evidence:

[US03 Validation](../Evidence/US03/validation-us03.png)

Verified during implementation:

- Successful initial relational migration
- Rejection of invalid foreign keys
- Rejection of duplicate active seat allocations
- Rejection of negative prices
- Rejection of duplicate emails
- Rejection of cross-event category assignments
- Reallocation of cancelled seats
- Successful AutoMapper configuration tests
- Successful development initialization
- Minimum relational seed counts
- No duplicate active allocations in the inspected database

## 10. Limitations and Future Work

- Concrete repository implementations remain pending.
- Authentication and authorization remain pending.
- API routes and PATCH processing remain pending.
- Atomic seat hold and booking coordination remain pending.
- AWS storage integration remains pending.
- Demo tickets do not yet contain QR codes.
- Complete clean-environment initialization remains unverified.
- Development fixture credentials must never be used in production.

## 11. Related Issues

- #26 - US03 Data model and shared contracts
- #27 - Design specification
- #28 - Relational schema and migrations
- #29 - Shared contracts and mapping
- #30 - Seed and storage initialization
- #31 - Test bed validation
- #32 - Documentation and evidence
- #33 - Final acceptance
