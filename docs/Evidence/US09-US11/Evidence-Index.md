# US09–US11 Evidence Index

Captured December 7–8, 2026. Selected supporting screenshots; not a complete test transcript. See [release runbook](../../MD/US09-US10-ReleaseRunbook.md) and [validation report](../../MD/US11-Validation.md) for full recorded results.

| Evidence | Description | Original screenshot |
|---|---|---|
| [RDS-Private-and-S3-Object-Count](RDS-Private-and-S3-Object-Count.png) | RDS available, PubliclyAccessible=False; S3 total 20 objects. | Screenshot 2026-12-07 224646.png |
| [API-Acceptance-Pass](API-Acceptance-Pass.png) | Successful API acceptance output; screenshot shows final portion, not all 47 checks. | Screenshot 2026-12-07 231038.png |
| [Apigee-Revision2-Debug](Apigee-Revision2-Debug.png) | Revision 2 debug session with successful HTTP 200 transactions. | Screenshot 2026-12-08 165408.png |
| [MVC-Event-Final](MVC-Event-Final.png) | Final revised event and seat list. | Screenshot 2026-12-08 172134.png |
| [MVC-Seat-Hold](MVC-Seat-Hold.png) | Reserved seat and hold confirmation controls. | Screenshot 2026-12-08 172203.png |
| [MVC-Booking-Confirmed](MVC-Booking-Confirmed.png) | Confirmed booking and ticket download control. | Screenshot 2026-12-08 172234.png |
| [MVC-Replacement-Seats](MVC-Replacement-Seats.png) | Replacement seat selection. | Screenshot 2026-12-08 172546.png |
| [MVC-Booking-Replaced](MVC-Booking-Replaced.png) | Booking after seat replacement. | Screenshot 2026-12-08 172634.png |
| [MVC-Booking-Cancelled](MVC-Booking-Cancelled.png) | Cancelled booking and tickets. | Screenshot 2026-12-08 172737.png |
| [Concurrency-Test-Setup](Concurrency-Test-Setup.png) | Two successful customer logins and available seats. | Screenshot 2026-12-08 182210.png |
| [Booking-Single-Active-Ticket](Booking-Single-Active-Ticket.png) | Booking 16 confirmed, $25, one active ticket. | Screenshot 2026-12-08 182701.png |
| [Lead-Seed-and-S3-Confirmation](Lead-Seed-and-S3-Confirmation.png) | Project lead confirms initialization counts and S3 public access settings. | Screenshot 2026-12-08 191723.png |

## Limitations

The selected screenshots do not independently establish every acceptance check, the full gateway test count, API-key rejection checks, natural expiry, or final ECS/ECR configuration. The project lead message is confirmation, not a direct AWS console capture. Cloud storage failure injection was not performed. Review images for sensitive information before publishing. Final evidence collection remains coordinated under US12.
