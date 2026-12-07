# US05 — Accounts and authorization
Candidate implementation for #49–53; #54–56 require execution and acceptance. Login sequence: ../Diagrams/US05/Login.mmd.

| Route | Access |
|---|---|
| GET /api/users | Admin |
| GET, HEAD, PUT, PATCH, DELETE /api/users/{id} | Owner or Admin (Admin accounts cannot be deactivated) |
| POST /api/users | Anonymous; Customer only |
| POST /api/users/login | Anonymous |
| PATCH /api/users/{id}/role | Admin; cannot change own role |

PATCH uses nullable fields, omitted fields unchanged. JWT one hour, issuer SwiftSeat, audience SwiftSeat.Web. Active account and current role checked on each token validation. Development uses ephemeral signing key unless configured. Production requires external Jwt__Key, HTTPS and durable session/data protection configuration for multiple replicas. MVC uses server-side in-memory session and antiforgery validation. No secrets committed.

Validation pending: build, tests, registration, duplicate email, wrong password, owner/admin/foreign access, expired JWT, role escalation, six verbs and MVC flows. Local HTTP is for development only. No claim of successful runtime validation.
