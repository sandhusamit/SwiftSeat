# SwiftSeat — Local Storage Infrastructure

## Overview

SwiftSeat supports local development without requiring live AWS storage resources.

## Components

- DynamoDB Local: `http://localhost:8000`
- Container-internal DynamoDB endpoint: `http://dynamodb:8000`
- Local filesystem storage through `IFileStorage` and `LocalFileStorage`.
- Configurable storage providers through ASP.NET Core configuration.

## Persistent Volumes

- `swiftseat-dynamodb-data`
- `swiftseat-file-storage-data`

## Permissions

DynamoDB runs as UID 1000. The `dynamodb-init` service initializes volume ownership before database startup.

The API runs as the non-root .NET application user. Its Dockerfile configures ownership of `/app/storage`.

## Startup

```powershell
docker compose up -d --build api
```

## Integration Testing

```powershell
dotnet test --filter "FullyQualifiedName~SwiftSeat.Tests.Integration"
```

DynamoDB Local must be running before executing the storage integration tests.

## Security

Local DynamoDB uses dummy AWS credentials. Production AWS access will use the appropriate IAM task role.