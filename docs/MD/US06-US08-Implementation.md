# US06–US08 — Application features (candidate)

Based on the accepted US03 schema and US05 account package. No new migration is required. Scope is an academic MVP for community events; purchases are simulated, no payment data is collected.

## Design decisions
- Public GET events lists published events; owner/admin can use `mine=true`. Event creation publishes immediately; organizers/admin can update their events. Cancellation/hiding is blocked while confirmed bookings exist. Completed events cannot be modified. Venue capacity bounds the cumulative number of seats. Setup adds a named category and numbered seats; existing categories are not edited.
- Five-minute conditional holds in DynamoDB, explicit expiry and ownership checks. All event-changing booking operations use SQL Server `sp_getapplock` for a transaction-scoped per-event lock. SQL filtered unique index remains final allocation authority. Failed acquisitions release any acquired seats; TTL is a fallback. Booking confirmation derives idempotent ticket codes from user/event/seat/hold. PUT replaces seats using a new hold; PATCH and DELETE cancel, leaving history. SQL commit is the authority; Dynamo inventory is a best-effort projection, not an allocation lock. Explicit retry endpoint reconciles inventory and retries ticket delivery. No distributed transaction or background retry worker. A failed response can be retried with the same hold.
- QR ticket is PNG (portable across Linux and Windows), replacing the seeded placeholder PDF when requested. Storage key `tickets/{bookingId}/{ticketId}.png`; private S3 or local. Ticket file requires owner/admin and active confirmed booking. QR contains ticket code, not personal information. Activity keys are deterministic. Poster upload accepts JPEG/PNG signature and <=5 MB; object is private, API serves public published posters or owner/admin drafts. Orphan poster versions are not automatically cleaned up. No production-grade image decoder or malware scanner.

## Routes

Each resource provides GET collection, GET by ID, POST, PUT by ID, PATCH by ID and DELETE by ID. HEAD is additional. JWT authorization applies separately from gateway key.

| Method and path | Behavior |
|---|---|
| GET /api/events | Published events, category/city/fromUtc, page/pageSize, mine |
| GET/HEAD /api/events/{id} | Public published or owner/admin |
| POST /api/events | Organizer/admin create |
| PUT/PATCH/DELETE /api/events/{id} | Owner/admin update or cancel |
| GET /api/events/venues | Seeded venues |
| POST/GET /api/events/{id}/seats | Setup / list availability |
| POST/GET /api/events/{id}/poster | Authorized upload / permitted retrieval |
| GET /api/bookings | Own bookings, admin all |
| GET/HEAD /api/bookings/{id} | Owner/admin |
| POST /api/bookings/holds | Acquire 1–10 available seats |
| DELETE /api/bookings/holds/{holdId}?eventId=&seatIds= | Release own hold |
| POST /api/bookings | Confirm valid hold |
| PUT /api/bookings/{id} | Owner replaces seats with a new hold |
| PATCH /api/bookings/{id} | status Cancelled |
| DELETE /api/bookings/{id} | Cancel, preserve audit history |
| POST /api/bookings/{id}/retry | Reconcile inventory and retry delivery |
| GET /api/bookings/{id}/tickets/{ticketId} | Active owner/admin QR download |

## Parent diagrams
- [Event lifecycle](../Diagrams/US06/EventLifecycle.mmd)
- [Booking sequence](../Diagrams/US07/BookingSequence.mmd)
- [Hold states](../Diagrams/US07/HoldState.mmd)
- [Ticket issuance](../Diagrams/US08/TicketIssuance.mmd)

## Local verification
Use existing ignored .env. Start Docker Desktop, set COMPOSE_BAKE=false if required, build and start compose, run `docker compose run --rm --no-deps api --seed` only on local fake data, then `dotnet test` and `powershell -File docs/Scripts/Test-Application.ps1`. This script creates disposable fake users/events; it soft-cancels them rather than deleting data. It tests the core API verbs, role restrictions, competing holds sequentially, replay, replacement and ticket authorization. Run the MVC equivalents manually at http://localhost:7100 (register/login/account, organizer create/edit/seat setup/poster/cancel, customer hold/confirm/history/replace/download/cancel). Test true parallel requests, expired hold, expired token, poster upload/access, and failure/retry separately. Save actual evidence only after success.

## Cloud handoff
API requires `Jwt__Key` (>=32 UTF-8 bytes, random external secret); `Database__Host`, `Database__Username`, `Database__Password` or full external ConnectionStrings__SwiftSeatDb; `DynamoDB__Provider=AWS`, `DynamoDB__Region=us-east-1`; `Storage__Provider=AWS`, `Storage__Region=us-east-1`, `Storage__BucketName=<private bucket>`. Task IAM roles from US04; no credentials in image. Run `--migrate` from ECS network. RDS certificate trust must be verified; do not disable TLS validation for production. Cloud seed still requires a separate authorized initialization procedure; the existing --seed command intentionally rejects AWS storage. MVC uses secure cookies in Production and requires HTTPS at its public endpoint. Local HTTP is Development only. Multi-instance MVC session/data protection and stable gateway address need deployment planning. Merge with US04 carefully: both stories change API Program.cs; preserve cloud configuration and this batch's auth, storage and repository registrations. Do not overwrite teammates' work. 

## Acceptance status
Implementation candidate for #58–63, #68–73 and #78–83; runtime acceptance #64–66, #74–76, #84–86 and report screenshots are pending. This package was statically inspected, not compiled or deployed in the generation environment. Do not close issues until verified; document any waived criteria.
