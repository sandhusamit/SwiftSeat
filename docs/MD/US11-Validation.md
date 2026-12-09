# US11 — Application Validation and Acceptance Testing

## 1. Purpose

This document records the functional, integration, security, concurrency,

and regression testing performed for the SwiftSeat application.

Testing was conducted against the local Docker test bed, the deployed

AWS API, the Apigee API gateway, and the deployed MVC frontend.

The objective was to verify that the application meets the acceptance

requirements for Users, Events, Bookings, seat reservations, ticket

generation, authorization, and cloud integration.

## 2. Release Information

| Item | Value |
| --- | --- |
| Project | SwiftSeat |
| User stories | US09, US10, US11 |
| US11 issue | #106 |
| Integration branch | feature/87-US09/integration |
| Deployed release SHA | 7cddb789a056 |
| Testing dates | December 7–8, 2026 |
| Tested by | Dray D'Cruz |
| Project lead | Samit Sandhu |
| AWS region | us-east-1 |
| Deployment platform | AWS ECS Fargate |
| API gateway | Google Cloud Apigee |
| API endpoint | https://swiftseat-api.test:8080 |
| MVC endpoint | https://swiftseat-web.test:8080 |
| Gateway endpoint | https://34.120.252.179.nip.io/swiftseat/ |

Deployment configuration is documented in

[US09-US10 Release Runbook](US09-US10-ReleaseRunbook.md).

## 3. Testing Approach

Testing included:

* Direct cloud API acceptance testing.
* API gateway integration testing.
* API key enforcement and JWT authorization testing.
* Manual cloud MVC acceptance testing.
* Automated .NET tests.
* Local API acceptance testing.
* Extended local regression testing.
* Concurrent seat reservation and booking confirmation testing.
* Natural seat hold expiry and reallocation testing.
* Ticket storage failure and recovery testing in the local environment.
* Verification of temporary test record cleanup.

Disposable test records were used for operations that modified

application data. Shared cloud infrastructure was not intentionally

disrupted during failure testing.

## 4. Test Results Summary

| Testing category | Passed | Executed | Result |
| --- | ---: | ---: | --- |
| Direct cloud API health checks | 2 | 2 | PASS |
| Direct cloud API functional checks | 47 | 47 | PASS |
| Apigee API key enforcement | 3 | 3 | PASS |
| Gateway API functional checks | 47 | 47 | PASS |
| Required cloud MVC operations | 18 | 18 | PASS |
| Additional MVC HEAD operations | 3 | 3 | PASS |
| Automated .NET tests | 5 | 5 | PASS |
| Local API acceptance tests | 47 | 47 | PASS |
| Extended local regression tests | 31 | 31 | PASS |
| Total accepted baseline | 203 | 203 | PASS |

The project lead accepted the 203 completed baseline checks.

Additional cloud concurrency, natural hold expiry, seat reallocation,

and cleanup validation were subsequently completed successfully.

These additional scenarios are documented separately below and are

not included in the baseline total.

Cloud storage failure injection was waived by the project lead.

## 5. Direct Cloud API Validation

The deployed API was tested using its trusted HTTPS endpoint.

| Validation | Result |
| --- | --- |
| Liveness endpoint | HTTP 200 |
| Readiness endpoint | HTTP 200 |
| Users acceptance operations | PASS |
| Events acceptance operations | PASS |
| Bookings acceptance operations | PASS |
| Authentication and authorization | PASS |
| Seat inventory and hold operations | PASS |
| Ticket generation and retrieval | PASS |
| Booking cancellation | PASS |
| Duplicate booking prevention | PASS |

All 47 functional checks and both health checks passed.

## 6. Apigee Gateway Validation

The API acceptance suite was repeated through the deployed Apigee

proxy, revision 2, in the eval environment.

| API key scenario | Expected | Actual | Result |
| --- | ---: | ---: | --- |
| Valid consumer key | 200 | 200 | PASS |
| Missing consumer key | 401 | 401 | PASS |
| Invalid consumer key | 401 | 401 | PASS |

All 47 gateway functional checks passed.

JWT authentication and role-based authorization remained enforced

when requests were forwarded through the gateway.

The developer portal was published, and its API documentation was

verified using a signed-out browser.

Apigee debug transactions confirmed successful requests from the

deployed MVC application during browser testing.

## 7. Cloud MVC Acceptance Testing

The deployed MVC application was tested using administrator,

organizer, and customer accounts.

### 7.1 Users

| Operation | Validation | Result |
| --- | --- | --- |
| GET collection | Administrator account listing | PASS |
| GET by ID | Retrieve individual account | PASS |
| POST | Register temporary customer | PASS |
| PUT | Replace customer account details | PASS |
| PATCH | Update customer account details | PASS |
| DELETE | Deactivate temporary customer | PASS |
| HEAD | Check account existence | PASS |

### 7.2 Events

| Operation | Validation | Result |
| --- | --- | --- |
| GET collection | Browse available events | PASS |
| GET by ID | View individual event details | PASS |
| POST | Create disposable organizer event | PASS |
| PUT | Replace event details | PASS |
| PATCH | Update event details | PASS |
| DELETE | Cancel disposable event | PASS |
| HEAD | Check event existence | PASS |

Additional organizer validation included event publication,

ticket pricing, and seat inventory setup.

### 7.3 Bookings

| Operation | Validation | Result |
| --- | --- | --- |
| GET collection | View customer bookings | PASS |
| GET by ID | View individual booking details | PASS |
| POST | Confirm booking using reserved seat | PASS |
| PUT | Replace booked seat | PASS |
| PATCH | Cancel booking | PASS |
| DELETE | Cancel separate disposable booking | PASS |
| HEAD | Check booking existence | PASS |

All 18 required MVC operations and three additional HEAD

operations passed.

### 7.4 End-to-End Customer Workflow

The following customer workflow was successfully demonstrated:

1. Authenticate as a customer.
2. Browse published events.
3. Select an available seat.
4. Acquire a temporary seat hold.
5. Confirm a booking using simulated payment.
6. View the confirmed booking.
7. Download the generated QR ticket.
8. Replace the booked seat.
9. Verify cancellation of the previous ticket.
10. Verify generation of the replacement ticket.
11. Cancel the booking.
12. Verify the cancelled ticket state.

Result: PASS.

No real payment processing was performed.

### 7.5 Organizer and Administrator Workflows

The organizer successfully created, published, updated, configured

seats for, and cancelled a disposable event.

The administrator successfully listed, retrieved, replaced, updated,

and deactivated a temporary customer account.

Result: PASS.

## 8. Authentication and Authorization

| Security scenario | Result |
| --- | --- |
| Valid administrator login | PASS |
| Valid organizer login | PASS |
| Valid customer login | PASS |
| Incorrect password rejected | PASS |
| Duplicate email registration rejected | PASS |
| Missing JWT rejected | PASS |
| Invalid JWT rejected | PASS |
| Expired JWT rejected in local regression | PASS |
| Unauthorized account access rejected | PASS |
| Unauthorized account listing rejected | PASS |
| Role escalation rejected | PASS |
| Customer event creation rejected | PASS |
| Unauthorized organizer modification rejected | PASS |
| Foreign booking access rejected | PASS |
| Foreign seat hold confirmation rejected | PASS |
| Unauthorized ticket access rejected | PASS |
| Deactivated account JWT rejected | PASS |
| Missing and invalid API keys rejected | PASS |

The security scenarios were exercised across the direct API,

gateway API, and local regression suites.

## 9. Additional Cloud Concurrency Testing

Additional concurrency testing was performed through Apigee

using disposable event ID 15.

Two authenticated customer accounts were used to submit competing

seat hold requests.

### 9.1 Competing Seat Holds

Both customers attempted to reserve seat ID 37 concurrently.

| Validation | Actual result |
| --- | --- |
| Successful hold | HTTP 200 |
| Competing hold rejected | HTTP 409 |
| Double reservation prevented | PASS |

### 9.2 Concurrent Booking Confirmation

Two concurrent booking confirmation requests were submitted

using the successful hold.

| Validation | Actual result |
| --- | --- |
| Booking creation | HTTP 201 |
| Idempotent confirmation retry | HTTP 200 |
| Returned booking IDs | Both returned booking 16 |
| Duplicate booking prevention | PASS |
| Booking retrieval | HTTP 200 |
| Persisted booking status | Confirmed |
| Server-calculated amount | $25.00 |
| Active ticket count | 1 |

The application prevented duplicate bookings and duplicate active

tickets during concurrent confirmation requests.

Result: PASS.

## 10. Additional Cloud Hold Expiry Testing

Natural hold expiry was tested using disposable seat inventory

belonging to event ID 15.

The successful expiry test used seat ID 39.

| Validation | Actual result |
| --- | --- |
| Temporary hold acquired | Successful |
| Recorded hold expiration | December 8, 2026, 18:35:05 EST |
| Wait completed | December 8, 2026, 18:35:15 EST |
| Expired hold confirmation | HTTP 409 |
| Another customer acquired expired seat | HTTP 200 |
| Replacement hold released | HTTP 204 |

The application correctly rejected an expired hold and allowed

another customer to reserve the released seat.

Result: PASS.

An earlier expiry attempt was submitted before the hold had expired,

resulting in a successful booking. This was a test execution timing

error rather than an application defect.

The scenario was repeated after the recorded expiration time and

passed. The additional booking was cancelled during cleanup.

## 11. Local Automated and Acceptance Testing

### 11.1 Automated .NET Tests

Command:

&#x20;   dotnet test


| Result | Count |
| --- | ---: |
| Passed | 5 |
| Failed | 0 |
| Skipped | 0 |

Five non-blocking xUnit1051 cancellation token warnings were

reported. No automated test failures occurred.

### 11.2 Local API Acceptance

Command:

&#x20;   .\\docs\\Scripts\\Test-Application.ps1


Result: 47/47 checks passed.

### 11.3 Extended Local Regression

Command:

&#x20;   powershell.exe -NoProfile -Command "\& '.\\docs\\Scripts\\Test-SwiftSeat-RemainingLocal.ps1'"


Result: 31/31 checks passed.

Extended regression coverage included:

* Venue retrieval.
* Organizer ownership restrictions.
* Event search and combined filtering.
* Date filtering.
* Pagination validation.
* Poster upload and retrieval.
* Seat inventory creation.
* Concurrent competing seat holds.
* Concurrent booking confirmation.
* Idempotent booking retry.
* Duplicate ticket prevention.
* Server-calculated booking amounts.
* Expired hold rejection.
* Expired seat reallocation.
* Ticket storage failure and recovery.
* Booking persistence during storage failure.
* DynamoDB ticket activity logging.
* Expired JWT rejection.

## 12. Storage Failure and Recovery

Storage failure injection was performed only in the isolated

local test environment.

| Validation | Actual result | Result |
| --- | --- | --- |
| Ticket retry during unavailable storage | HTTP 503 | PASS |
| Booking remains accessible | HTTP 200 | PASS |
| SQL booking confirmation survives failure | Confirmed | PASS |
| Ticket retry after storage recovery | HTTP 200 | PASS |
| Duplicate ticket metadata prevented | Verified | PASS |
| Recovered ticket download | HTTP 200 | PASS |
| DynamoDB ticket activity recorded | Verified | PASS |

The application preserved the confirmed booking when ticket

storage became unavailable and successfully recovered ticket

generation after storage was restored.

The project lead explicitly waived cloud-specific storage failure

injection to avoid disrupting shared AWS infrastructure.

Local failure and recovery testing was accepted for implementation

validation.

Cloud-specific storage failure injection remains NOT TESTED.

## 13. Temporary Test Record Cleanup

Disposable records were cancelled using the application's normal

API operations.

| Record | Cancellation response | Verified final status |
| --- | --- | --- |
| Booking 16 | HTTP 204 | Cancelled |
| Booking 17 | HTTP 204 | Cancelled |
| Event 15 | HTTP 204 | Cancelled |

Subsequent GET requests returned HTTP 200 and confirmed the

Cancelled status of all three records.

The replacement seat hold was also released with HTTP 204.

No direct database deletion or infrastructure deletion was

performed during this cleanup.

Cancelled records remain available for application history.

## 14. Troubleshooting and Resolutions

| Issue | Resolution | Outcome |
| --- | --- | --- |
| Local API readiness returned HTTP 503 | Applied database migrations and initialized local fixtures | Readiness returned HTTP 200 |
| Downloaded gateway script execution restricted | Unblocked the specific reviewed script | Gateway tests passed |
| PowerShell 7 empty AWS profile environment variable | Removed profile variables and executed the extended local regression using Windows PowerShell | 31/31 checks passed |
| Premature hold expiry confirmation | Repeated the test after the recorded expiration time | HTTP 409 returned |
| xUnit cancellation token warnings | Recorded as non-blocking warnings | 5/5 tests passed |

No application source code changes were required to resolve

these testing execution issues.

Cloud deployment troubleshooting is documented separately in

the US09-US10 release runbook.

## 15. Evidence and Traceability

| Evidence item | Status |
| --- | --- |
| Release SHA and ECR image digests | Verified |
| Running API and MVC ECS tasks | Verified |
| API liveness and readiness | Verified |
| Direct API acceptance results | Verified |
| Gateway acceptance results | Verified |
| API key enforcement | Verified |
| MVC Users, Events, and Bookings operations | Verified |
| Customer QR ticket download | Verified |
| Apigee MVC request transactions | Verified |
| Developer portal publication | Verified |
| Local automated test results | Verified |
| Local API acceptance results | Verified |
| Extended local regression results | Verified |
| Cloud concurrency and expiry results | Verified |
| Disposable test record cleanup | Verified |
| Exact SQL seed count evidence | Verified through CloudWatch and confirmed by project lead; 80 SQL records across seven tables |
| MVC task definition image digest and log evidence | Verified; CloudWatch confirms successful Apigee requests |
| DynamoDB TTL configuration evidence | Verified; ENABLED on SeatHolds using ExpiresAt |
| S3 bucket privacy evidence | Confirmed by project lead; all four S3 Block Public Access settings enabled and no bucket policy exists. Independent verification restricted by IAM permissions |
| Final screenshot evidence index | Supporting screenshots collected and indexed in [US09-US11 Evidence Index](../Evidence/US09-US11/Evidence-Index.md); final sensitive-information review pending |
| Local demonstration evidence | Verified; four containers running, API readiness HTTP 200, MVC seeded events displayed |

### 15.1 Cloud Initialization and S3 Security Confirmation

The project lead confirmed the following initial seed counts on December 8, 2026. All initialization counts were verified through CloudWatch.

| RDS table | Verified count |
| --- | ---: |
| Users | 10 |
| Venues | 10 |
| Events | 10 |
| TicketCategories | 10 |
| EventSeats | 20 |
| Bookings | 10 |
| Tickets | 10 |
| **Total SQL records** | **80** |

| DynamoDB table | Verified count |
| --- | ---: |
| SeatInventory | 20 |
| SeatHolds | 10 |
| ActivityLogs | 10 |
| **Total** | **40** |

| S3 fixtures | Verified count |
| --- | ---: |
| Posters | 10 |
| Tickets | 10 |
| **Total** | **20** |

All four S3 Block Public Access settings are enabled. No bucket policy exists. These settings were confirmed by the project lead; independent verification was restricted by IAM permissions.

Counts reflect initial seeding, not necessarily the current state after acceptance testing and hold expiry. These confirmations do not change the 203-check baseline.

Sensitive credentials, consumer keys, passwords, JWTs, private

certificate material, and secret values must not be committed

to the repository.

Final screenshot collection and recording must be completed

before infrastructure cleanup.

## 16. Testing Limitations

* Cloud storage failure injection was waived by the project lead.
* Local storage failure and recovery testing passed.
* The deployment uses temporary public IP addresses and a

  demonstration certificate authority.

* Demo certificate revocation information was unavailable during

  command-line health validation. Best-effort revocation checking

  was used without disabling certificate chain or hostname checks.

* The deployment is intended for academic demonstration and

  does not establish production high availability.

* Payment confirmation is simulated.
* The test results apply to release SHA 7cddb789a056.
* Outstanding evidence must be collected or accepted by the

  project lead before final sign-off.

## 17. Conclusion

The SwiftSeat application successfully completed the approved

cloud and local functional testing scope.

The 203 baseline checks passed and were accepted by the project

lead. Additional cloud concurrency, idempotency, natural hold

expiry, seat reallocation, and cleanup scenarios also passed.

The deployed MVC frontend successfully communicated through

Apigee with the AWS-hosted API. Customer, organizer, and

administrator workflows were validated, including event

management, booking confirmation, ticket generation, and

cancellation.

Cloud-specific storage failure injection remains an approved

testing limitation.

All seven deployment and testing options have been completed

within the approved scope. Final evidence collection,

documentation review, pull request approval, recording,

and infrastructure cleanup remain subject to the project

closeout process.
