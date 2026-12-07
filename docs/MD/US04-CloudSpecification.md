# US04 — Initial Cloud Test Bed

## 1. Objective

Establish a minimal AWS deployment environment and validate the deployment path before feature integration.

## 2. Architecture

- Region: us-east-1
- Network: Default VPC with six availability-zone subnets
- Compute: Standalone ECS Fargate tasks
- Container registry: Amazon ECR
- Relational storage: Amazon RDS SQL Server Express
- NoSQL storage: Amazon DynamoDB
- Object storage: Private Amazon S3 bucket
- Logging: Amazon CloudWatch
- API management: Apigee

### Diagrams

- [Deployment diagram](../Diagrams/US04/Deployment.mmd)
- [Health sequence diagram](../Diagrams/US04/HealthSequence.mmd)

## 3. IAM Role Matrix

| Identity | Responsibility |
|---|---|
| swiftseat-admin | Infrastructure provisioning through the named AWS CLI profile |
| swiftseat-ecs-execution-role | ECR image retrieval, CloudWatch logging and database secret injection |
| swiftseat-ecs-task-role | Resource-scoped DynamoDB and S3 application access |

The provisioning identity currently has AdministratorAccess. Least-privilege developer access requires further verification.

## 4. Network Configuration

- VPC CIDR: 172.31.0.0/16
- Web security group: TCP 8080 from approved tester
- API security group: TCP 8080 from approved tester and Web security group
- Database security group: TCP 1433 from API security group
- RDS public access: Disabled
- ECS public IP: Enabled for initial smoke testing
- Gateway ingress: Pending Apigee configuration

## 5. Cost and Cleanup Strategy

- Use standalone Fargate tasks instead of continuously running services.
- Use a small SQL Server Express instance.
- Use DynamoDB on-demand capacity.
- Avoid NAT gateways and load balancers.
- Retain CloudWatch logs for seven days.
- Configure AWS budget notifications.
- Stop or remove temporary resources following validation.
- Preserve deployment instructions and evidence for US09.
- Remove remaining project resources after final demonstration.

## 6. Acceptance Tests

| Test | Expected result | Status |
|---|---|---|
| ECR image publication | API and MVC images available | Passed |
| ECS startup | API container running | Passed |
| API liveness | HTTP 200 | Passed |
| CloudWatch logging | Application startup recorded | Passed |
| RDS connectivity | Successful SQL query | Pending |
| DynamoDB connectivity | Successful read/write | Pending |
| S3 connectivity | Successful upload/read/delete | Pending |
| Apigee valid key | Successful request | Pending |
| Apigee missing key | Request rejected | Pending |
| Cleanup | Temporary resources suspended or removed | Pending |

## 7. Implementation Handoff

The initial API smoke image has been deployed successfully.

An updated cloud-v1 API image includes cloud database configuration and a one-off EF Core migration command. It has been published to ECR but has not yet been deployed or validated against RDS.

Remaining integration and deployment validation belong to subsequent US04 tasks.

## 8. Limitations

The initial deployment uses HTTP for restricted smoke testing. Production-grade TLS, least-privilege provisioning permissions and gateway access restrictions require further configuration.

Design documentation was consolidated after initial infrastructure provisioning.