# SwiftSeat â€” US03 Data Model and Shared Contracts

## 1. Overview

| Property | Value |
|---|---|
| User Story | US03 â€” Data model and shared contracts |
| Parent Issue | #26 |
| Design Issue | #27 |
| Milestone | M1 â€” Foundation |
| Dependency | US02 |
| Version | 1.0 |

Establish the relational schema, storage models, shared contracts and repository interfaces required for subsequent SwiftSeat features.

## 2. Data Ownership

| Storage | Responsibility |
|---|---|
| SQL Server / RDS | Users, venues, events, ticket categories, seats, bookings and tickets |
| DynamoDB | Seat inventory, temporary holds and activity logs |
| S3 | Event posters and digital tickets |
| Local filesystem | Development substitute for S3 |

SQL Server is the authoritative source for confirmed bookings and ticket allocations.

## 3. Relational Database Design

Database name: `SwiftSeatDb`

### Users

| Field | Type | Constraint |
|---|---|---|
| UserId | int | PK, Identity |
| FullName | nvarchar(150) | Required |
| Email | nvarchar(254) | Required, Unique, Normalized |
| PasswordHash | nvarchar(512) | Required |
| Role | nvarchar(20) | Required |
| IsActive | bit | Default true |
| CreatedAtUtc | datetime2 | Required |

Roles: Customer, Organizer, Admin.

### Venues

| Field | Type | Constraint |
|---|---|---|
| VenueId | int | PK, Identity |
| Name | nvarchar(150) | Required |
| Address | nvarchar(250) | Required |
| City | nvarchar(100) | Required |
| Capacity | int | Greater than zero |

### Events

| Field | Type | Constraint |
|---|---|---|
| EventId | int | PK, Identity |
| OrganizerId | int | FK â€” Users |
| VenueId | int | FK â€” Venues |
| Title | nvarchar(200) | Required |
| Description | nvarchar(2000) | Required |
| Category | nvarchar(100) | Required |
| StartAtUtc | datetime2 | Required |
| EndAtUtc | datetime2 | After StartAtUtc |
| Status | nvarchar(20) | Required |
| PosterKey | nvarchar(512) | Nullable |

Statuses: Draft, Published, Cancelled, Completed.

### TicketCategories

| Field | Type | Constraint |
|---|---|---|
| TicketCategoryId | int | PK, Identity |
| EventId | int | FK â€” Events |
| Name | nvarchar(100) | Required |
| Price | decimal(18,2) | Non-negative |

Unique constraint: EventId + Name.

### EventSeats

| Field | Type | Constraint |
|---|---|---|
| EventSeatId | int | PK, Identity |
| EventId | int | FK â€” Events |
| TicketCategoryId | int | FK â€” TicketCategories |
| SeatLabel | nvarchar(30) | Required |

Unique constraint: EventId + SeatLabel.

The selected ticket category must belong to the same event.

### Bookings

| Field | Type | Constraint |
|---|---|---|
| BookingId | int | PK, Identity |
| UserId | int | FK â€” Users |
| EventId | int | FK â€” Events |
| TotalAmount | decimal(18,2) | Non-negative |
| Status | nvarchar(20) | Required |
| CreatedAtUtc | datetime2 | Required |

Statuses: Pending, Confirmed, Cancelled.

### Tickets

| Field | Type | Constraint |
|---|---|---|
| TicketId | int | PK, Identity |
| BookingId | int | FK â€” Bookings |
| EventSeatId | int | FK â€” EventSeats |
| EventId | int | FK â€” Events |
| UnitPrice | decimal(18,2) | Non-negative |
| TicketCode | nvarchar(100) | Unique |
| FileKey | nvarchar(512) | Nullable |
| Status | nvarchar(20) | Required |

Statuses: Active, Cancelled.

A filtered unique index on EventSeatId where Status = 'Active' prevents duplicate active seat allocations.

## 4. Database Integrity

- Enforce foreign keys and required fields.
- Use decimal(18,2) for monetary values.
- Store timestamps in UTC.
- Restrict deletion of referenced historical records.
- Enforce permitted status and role values.
- Use composite foreign keys and alternate keys to enforce event consistency between categories, seats, bookings and tickets.
- Calculate booking totals server-side.
- Create bookings and their active ticket allocations within a SQL transaction.
- Never persist plaintext passwords.

## 5. DynamoDB Design

### SeatInventory

Partition key: EventId (Number)

Sort key: EventSeatId (Number)

Attributes:

- Status: Available or Booked
- BookingId
- UpdatedAtUtc

Permanent inventory records do not expire.

### SeatHolds

Partition key: EventId (Number)

Sort key: EventSeatId (Number)

Attributes:

- HoldId
- HeldByUserId
- ExpiresAt

ExpiresAt is a Unix timestamp in seconds and is the TTL attribute.

Conditional writes prevent simultaneous acquisition of the same seat. Expired holds may be replaced without waiting for TTL deletion.

Booking confirmation must validate hold ownership and expiration. SQL Server provides the final duplicate-allocation protection.

### ActivityLogs

Partition key: UserId (Number)

Sort key: ActivityKey (String)

Attributes:

- Action
- EntityId
- CreatedAtUtc
- Details

ActivityKey combines a UTC timestamp and unique identifier.

Activity records must not contain passwords, credentials or authentication tokens.

## 6. Object Storage

Use identical object keys for local storage and S3.

- Posters: `posters/{eventId}/{fileId}.jpg`
- Tickets: `tickets/{bookingId}/{ticketId}.pdf`

SQL Server stores object keys rather than file contents.

Ticket files are private and require authorization before retrieval.

## 7. Shared DTO Contracts

All DTOs reside in SwiftSeat.Contracts.

### Users

**UserDto**

UserId, FullName, Email, Role, IsActive, CreatedAtUtc

**CreateUserRequest**

FullName, Email, Password

**UpdateUserRequest**

FullName, Email

### Events

**EventDto**

EventId, OrganizerId, VenueId, Title, Description, Category, StartAtUtc, EndAtUtc, Status, PosterKey

**CreateEventRequest**

VenueId, Title, Description, Category, StartAtUtc, EndAtUtc

**UpdateEventRequest**

VenueId, Title, Description, Category, StartAtUtc, EndAtUtc

### Bookings

**BookingDto**

BookingId, UserId, EventId, TotalAmount, Status, CreatedAtUtc, Tickets

**CreateBookingRequest**

EventId, EventSeatIds, HoldId

**UpdateBookingRequest**

EventSeatIds, HoldId

Booking modifications are permitted only while pending.

### Supporting Contracts

- TicketDto
- EventSeatDto
- TicketCategoryDto
- VenueDto
- CreateHoldRequest
- HoldDto
- LoginRequest
- AuthResponse

PasswordHash must never appear in response DTOs.

OrganizerId, UserId, Role, booking totals and ticket prices must not be accepted as trusted client-supplied values.

## 8. API Route and Authorization Matrix

### UsersController

| Method | Route | Authorization |
|---|---|---|
| GET | /api/users/{id} | Self or Admin |
| POST | /api/users | Public registration |
| PUT | /api/users/{id} | Self or Admin |
| PATCH | /api/users/{id} | Self or Admin |
| DELETE | /api/users/{id} | Self or Admin |
| HEAD | /api/users/{id} | Self or Admin |

DELETE logically deactivates the account.

Public registration always assigns the Customer role.

### EventsController

| Method | Route | Authorization |
|---|---|---|
| GET | /api/events/{id} | Public for published events; owner/Admin otherwise |
| POST | /api/events | Organizer or Admin |
| PUT | /api/events/{id} | Owner or Admin |
| PATCH | /api/events/{id} | Owner or Admin |
| DELETE | /api/events/{id} | Owner or Admin |
| HEAD | /api/events/{id} | Same as GET |

DELETE cancels the event rather than removing booking history.

### BookingsController

| Method | Route | Authorization |
|---|---|---|
| GET | /api/bookings/{id} | Owner or Admin |
| POST | /api/bookings | Authenticated Customer |
| PUT | /api/bookings/{id} | Owner; pending only |
| PATCH | /api/bookings/{id} | Owner; pending only |
| DELETE | /api/bookings/{id} | Owner or Admin |
| HEAD | /api/bookings/{id} | Owner or Admin |

DELETE cancels the booking and releases applicable allocations.

Collection discovery, authentication, holds and ticket retrieval endpoints are additional operations implemented in their respective feature stories.

## 9. HTTP Semantics

- GET: Retrieve resource representation.
- POST: Create resource; return 201 Created.
- PUT: Replace the complete mutable representation.
- PATCH: Update explicitly supplied mutable fields.
- DELETE: Perform authorized logical deletion or cancellation.
- HEAD: Return resource status and headers without a response body.

PATCH uses an explicitly allowlisted JSON object. Omitted fields remain unchanged. Null values are accepted only for nullable fields.

Reject attempts to modify immutable or server-controlled properties.

Expected response codes include 200, 201, 204, 400, 401, 403, 404 and 409.

## 10. Repository Contracts

Define asynchronous repository interfaces in SwiftSeat.Data.

- IUserRepository
- IEventRepository
- IBookingRepository
- ISeatInventoryRepository
- ISeatHoldRepository
- IActivityLogRepository

Relational repositories support retrieval, creation, updates and persistence.

Storage repositories expose operations appropriate to their respective storage technologies.

Use CancellationToken parameters for asynchronous operations.

AutoMapper profiles reside in SwiftSeat.API and map entities to response DTOs. Sensitive and server-controlled fields must be explicitly excluded from unsafe request mappings.

## 11. Migration Ownership

The developer assigned to #28 owns the initial domain migration.

- Migration project: SwiftSeat.Data
- Startup project: SwiftSeat.API
- Migration directory: Migrations
- Target database: SwiftSeatDb

Do not generate competing migrations in other task branches.

Update native and Docker database configuration to target SwiftSeatDb.

## 12. Seed and Initialization

Provide repeatable development initialization.

Seed relational records in foreign-key order:

1. Users
2. Venues
3. Events
4. TicketCategories
5. EventSeats
6. Bookings
7. Tickets

Provide at least ten valid records per domain table.

Create the DynamoDB tables and seed at least ten valid items per table. Configure TTL for SeatHolds in AWS and verify local behavior as supported by DynamoDB Local.

Provide local poster and ticket fixtures matching the stored object keys.

Initialization must not create duplicates when executed repeatedly.

Use fake development data only.

## 13. Acceptance Cases

| ID | Test | Expected Result |
|---|---|---|
| AC01 | Apply migration to empty database | Successful |
| AC02 | Insert invalid foreign key | Rejected |
| AC03 | Duplicate active seat allocation | Rejected |
| AC04 | Insert duplicate normalized email | Rejected |
| AC05 | Insert negative price | Rejected |
| AC06 | Insert cross-event seat allocation | Rejected |
| AC07 | Validate AutoMapper configuration | Successful |
| AC08 | Build API and MVC against contracts | Successful |
| AC09 | Run initialization twice | No duplicates |
| AC10 | Verify relational seed counts | At least 10 per domain table |
| AC11 | Verify DynamoDB seed counts | At least 10 per table |
| AC12 | Read poster and ticket fixtures | Successful |
| AC13 | Run automated integration tests | All pass |
| AC14 | Run local smoke tests | All pass |

## 14. Required Diagrams

- docs/Diagrams/US03/US03-ERD.mmd
- docs/Diagrams/US03/US03-ClassDiagram.mmd

## 15. Implementation Responsibilities

| Issue | Responsibility |
|---|---|
| #27 | Approve design specification |
| #28 | Entities, constraints and migrations |
| #29 | DTOs, mapping and repository contracts |
| #30 | Seed and storage initialization |
| #31 | Integration and acceptance testing |
| #32 | Documentation and evidence |
| #33 | Technical acceptance and merge |

## 16. Design Limitations

- Assigned seating only.
- One event per booking.
- Single-role accounts.
- Simulated purchases without payment processing.
- Cross-storage reconciliation will be implemented during booking management.
- Production authentication, authorization and business operations are implemented in subsequent user stories.

