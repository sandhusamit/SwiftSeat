# SwiftSeat - Local SQL Server Configuration



## 1. Purpose



Provide a local SQL Server database environment for SwiftSeat development using Docker. The configuration supports persistent database storage and secure local configuration without requiring AWS resources.



Related issue: #17 - Configure local SQL Server container



## 2. Prerequisites



- Docker Desktop

- Docker Compose

- SQL Server Management Studio (SSMS)

- .NET 10 SDK



## 3. SQL Server Configuration



| Component | Configuration |
|---|---|
| Compose service | sqlserver |
| Container name | swiftseat-sql |
| SQL Server version | SQL Server 2022 CU16 |
| Edition | Developer |
| Host address | 127.0.0.1 |
| Host port | 1433 |
| Container port | 1433 |
| Persistent volume | swiftseat-sql-data |



SQL Server runs locally inside a Docker container.



The host port is bound to localhost to prevent unnecessary external access.



## 4. Environment Variables



The repository includes a `.env.example` file containing the required SQL Server configuration variables.



Create a local `.env` file from the template:



```powershell

Copy-Item .env.example .env

```



Replace the password placeholder with a strong local SQL Server administrator password.



| Variable | Purpose |
|---|---|
| SQL\_SERVER\_PORT | SQL Server host port |
| MSSQL\_SA\_PASSWORD | SQL Server administrator password |
| MSSQL\_PID | SQL Server edition |
| ACCEPT\_EULA | Acceptance of the SQL Server license agreement |



The password must meet SQL Server password complexity requirements.



The `.env` file is excluded from Git through `.gitignore`.

Only `.env.example` should be committed to the repository.



## 5. Starting SQL Server



Ensure Docker Desktop is running.



From the repository root, execute:



```powershell

docker compose up -d sqlserver

```



Verify the container status:



```powershell

docker compose ps

```



The SQL Server container should report a healthy status.



## 6. Connecting Through SSMS



Open SQL Server Management Studio and use the following connection settings:



| Setting | Value |
|---|---|
| Server name | 127.0.0.1,1433 |
| Authentication | SQL Server Authentication |
| Username | sa |
| Password | Password configured in .env |
| Trust Server Certificate | Enabled for local development |



## 7. Persistent Storage



SQL Server database files are stored in a named Docker volume.



Volume name: `swiftseat-sql-data`



The volume allows database information to remain available when the SQL Server container is stopped or restarted.



Do not remove the persistent volume unless a complete database reset is required.



## 8. Stopping SQL Server



To stop only the SQL Server service:



```powershell

docker compose stop sqlserver

```



To stop the complete SwiftSeat environment:



```powershell

docker compose down

```



Avoid using `docker compose down -v` unless intentionally removing stored database information.



## 9. Validation Results



Validation date: November 30, 2026.



| Test | Result |
|---|---|
| Docker Compose configuration validation | PASS |
| SQL Server image download | PASS |
| Persistent volume creation | PASS |
| SQL Server container startup | PASS |
| SQL Server health check | PASS |
| SSMS connection | PASS |
| Test database creation | PASS |
| Test record insertion | PASS |
| Test record retrieval | PASS |
| Temporary test database cleanup | PASS |
| Local .env exclusion from Git | PASS |
| Data persistence after container restart | PASS |



## 10. Current Limitations



This configuration establishes the local SQL Server infrastructure.



Application database integration, Entity Framework Core configuration, DynamoDB Local and S3-compatible storage will be addressed through subsequent development issues.



No AWS resources are required for this local environment.

