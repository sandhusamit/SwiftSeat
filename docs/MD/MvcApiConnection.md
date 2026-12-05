# MVC to API Integration

## Implementation

SwiftSeat.Web communicates with SwiftSeat.API through a typed HttpClient registered using dependency injection.

- Configurable API base URL and request timeout.
- Optional server-side API key configuration for future Apigee integration.
- MVC health dashboard available at `/Health`.
- Controlled failure handling for unavailable API services and request timeouts.

## Environment Configuration

| Environment | MVC URL | API Base URL |
|---|---|---|
| Native HTTP | http://localhost:7100 | http://localhost:7101/ |
| Native HTTPS | https://localhost:7103 | https://localhost:7102/ |
| Docker Compose | http://localhost:7100 | http://api:8080/ |

Docker Compose overrides the API base URL through environment variables.

## Security

- Native HTTPS uses trusted .NET development certificates.
- Certificate validation is not bypassed.
- API credentials remain server-side.
- Local Docker communication uses HTTP.

## Validation

- Docker MVC-to-API communication: Passed.
- API outage handling: Passed.
- API recovery: Passed.
- Native HTTPS communication: Passed.

## Limitations

Apigee integration will be implemented in US10. The current health dashboard reports API readiness without detailed diagnostic information.