# US09–US10 — Cloud release runbook


## Scope and issue traceability

US09 #87–95: reuse approved US04 infrastructure (#89), release ECR digests (#90), standalone API (#91), separate MVC container (#92), direct tests and evidence (#93–95). US10 #96–105: reverse proxy/product (#98), three developers and app (#99), key verification (#100), public portal (#101), MVC gateway integration (#102), gateway tests and documentation (#103–105). No issue should be closed until its own acceptance checks pass.

Designs: [Release deployment](../Diagrams/US09/ReleaseDeployment.mmd), [Gateway request sequence](../Diagrams/US10/GatewaySequence.mmd).


## Prerequisites

- Work from the accepted US05–08 code, after reviewing any US04 changes from teammates. US04 remains independent until its acceptance gate is met. Reconcile any Program.cs conflicts; preserve AWS configuration and JWT middleware.
- AWS CLI profile `swiftseat`, correct account, `us-east-1`, Docker Linux engine, PowerShell on Windows. Use -Profile swiftseat for administrator preparation and the developer’s own named profile for deployment. Follow HANDOFF.md for split-stage commands; do not use the original combined workflow. No developer AWS keys in containers.
- Existing SwiftSeat VPC/subnets/security groups, ECR repositories, ECS cluster, CloudWatch groups, RDS with managed master secret, three DynamoDB tables and private S3 bucket. No duplicate infrastructure is created. Check route tables, budget, storage encryption and actual permissions; script is not a complete infrastructure recreation tool.
- Coordinate with the team before stopping the previous smoke API; task IP changes. Do not stop unrelated tasks (including TrimTime). RDS must be available. Verify the RDS master secret uses the default Secrets Manager KMS key or grant narrowly scoped KMS decrypt if a customer key is in use.
- Use synthetic data only. Cloud seeding resets passwords on existing demo01–10 accounts in the dedicated test database. Choose a unique private 16+ character demo password; never use a personal password. Keep it available for the tests. Existing dev defaults are never used by cloud seed. The seeder assumes dedicated pre-created tables and TTL; no infrastructure creation rights for the runtime role. Seeded holds are temporary; capture counts promptly. Seed task logs contain counts, not intended secret values.

## Release stage A — API

Run from repository root after committing the release code:

```powershell
Unblock-File .\docs\Scripts\Deploy-SwiftSeatRelease.ps1
.\docs\Scripts\Deploy-SwiftSeatRelease.ps1 -Stage Status
.\docs\Scripts\Deploy-SwiftSeatRelease.ps1 -Stage PrepareApi -Profile swiftseat -SeedDemo
# On Dray’s machine after receiving the preparation files:
.\docs\Scripts\Deploy-SwiftSeatRelease.ps1 -Stage Api -Profile swiftseat-dray -SeedDemo -HandoffDirectory C:\SwiftSeat-Handoff
```
The script builds from git archive HEAD, tags by 12-character commit SHA, pins ECS definitions to ECR digests, creates release-specific Secrets Manager values, and injects JSON keys using Fargate 1.4+ (LATEST). The one-off task applies EF migrations and seeds SQL/DynamoDB/S3; it must exit zero before the API task is launched. Existing ECR tags for that commit are reused, not overwritten. The RDS regional certificate bundle is installed into the release image and SQL TLS validation remains enabled. Runtime API uses the current RDS master user for this academic demo; production should use a separate least-privilege application SQL login.

The script creates an ephemeral private test CA and a server certificate for `swiftseat-api.test` and `swiftseat-web.test`. Public CA files and task definitions/metadata are saved outside the repo in `%LOCALAPPDATA%\SwiftSeat\release-<sha>`. It does not import the CA automatically. Private certificate/password and JWT key are stored in Secrets Manager; do not copy them into logs, screenshots, Git or team chat. TLS is on port 8080; HTTP is not accepted on release tasks. A test CA is not public production TLS. Browser trust must be explicitly installed on the authorized test workstation and removed at cleanup. For production, use a trusted public certificate and domain.

On your workstation, open the release metadata directory printed by the script. Inspect the public CA thumbprint and import that specific CA into CurrentUser Root (not a shared machine). Add the printed API public IP and `swiftseat-api.test` to the Windows hosts file (`C:\Windows\System32\drivers\etc\hosts`, administrator editor). Do not replace existing unrelated entries. Use `https://swiftseat-api.test:8080/health/live` and `/health/ready`; both must return 200. Do not use `-SkipCertificateCheck` or `curl -k` to transmit credentials. If TLS is rejected, diagnose certificate trust/hostname rather than disabling validation.

Run direct acceptance:

```powershell
.\docs\Scripts\Test-ReleaseApplication.ps1 -Base 'https://swiftseat-api.test:8080'
```
The test runner prompts for the private cloud demo password. It creates disposable synthetic records, checks expected statuses, cancels the test booking/event, deactivates the test account, and never prints tokens. It does not establish simultaneous concurrency, expiry, recovery or full MVC coverage. Record these separately in US11.


## Release stage B — Apigee

1. Confirm the existing Apigee organization, environment, hostname and pricing/credits. Do not create a second paid organization if one exists. The gateway must be able to reach the AWS target through a known approved outbound IPv4 CIDR. For Apigee X, inspect its provisioned NAT IPs; for Edge use the documented egress addresses for your environment. Do not use ingress DNS/IP as an egress allowlist. If there is no stable approved route, pause for team/administrator configuration; never open all ports to the world.

2. Add the exact approved egress CIDR(s) on TCP 8080 to `swiftseat-api-sg` (administrator). Keep tester access temporarily for direct grading checks. Example: `aws ec2 authorize-security-group-ingress --group-id $ApiSG --protocol tcp --port 8080 --cidr <approved-egress-ip>/32`. Do not expose RDS.

3. In the deployed Apigee environment create a truststore named `swiftseat-demo-ca`; import only the PUBLIC `SwiftSeat-Demo-CA.pem` from the release folder. The gateway needs to trust the issuing CA, not the PFX or JWT key.

4. Generate the proxy ZIP using `New-SwiftSeatProxy.ps1 -ApiIP <actual-api-public-ip>` and import as a proxy/new revision. If using an existing proxy, compare base path/revision and update its target instead of creating a duplicate. The supplied bundle uses Apigee X-style proxy configuration. For Edge add the actual secure virtual host to HTTPProxyConnection if needed. Base path `/swiftseat`; target `https://<IP>:8080`; strict TLS and expected certificate name `swiftseat-api.test`. Verify target TLS in the actual environment. If Apigee cannot use an IP target with explicit certificate name/truststore, use a real TLS hostname and certificate, not an insecure bypass.

5. Deploy revision to the correct environment. Create `SwiftSeat API Product` with that proxy and environment, operations covering `/api/**` and `/health/**` (or `/**` for the demo), GET/POST/PUT/PATCH/DELETE/HEAD. Use approval appropriate to the course. The VerifyAPIKey policy runs before routing and reads `x-api-key` (matching MVC); it removes only the app key before forwarding, not the Authorization header. JWT stays independent.

6. Register Adrian, Dray and the project lead using their actual consented emails in Apigee Developers. Register `SwiftSeat MVC` app for one developer, associate and approve the product, copy its consumer key privately. Do not share the consumer secret or screenshot keys. Developer registration is distinct from AWS IAM.

7. Set `$GatewayUrl` to `https://<actual-gateway-host>/swiftseat/`. Run `Test-SwiftSeatGateway.ps1 -GatewayUrl $GatewayUrl` for valid, missing and invalid keys; then run `Test-ReleaseApplication.ps1 -Base $GatewayUrl -Gateway` for the full selected API matrix. Use HTTPS only. The target IP changes when the task is replaced; update target, redeploy revision and repeat tests.

8. Create or reuse an integrated portal, publish the API product publicly and publish the site. Generate the OpenAPI spec from the local running API (`New-SwiftSeatPortalSpec.ps1`). Upload it as the API documentation source. Document `x-api-key`, JWT for protected operations and synthetic test data. Verify portal from a signed-out browser. Public documentation does not imply unrestricted API calls.

Official instructions: https://docs.cloud.google.com/apigee/docs/api-platform/tutorials/secure-calls-your-api-through-api-key-validation ; https://docs.cloud.google.com/apigee/docs/api-platform/publish/portal/publish-apis ; https://docs.cloud.google.com/apigee/docs/api-platform/reference/api-proxy-configuration-reference .


## Release stage C — MVC

From the same committed release SHA, run:

```powershell
.\docs\Scripts\Deploy-SwiftSeatRelease.ps1 -Stage PrepareWeb -Profile swiftseat -GatewayUrl $GatewayUrl
# On Dray’s machine after receiving admin-web.json:
.\docs\Scripts\Deploy-SwiftSeatRelease.ps1 -Stage Web -Profile swiftseat-dray -GatewayUrl $GatewayUrl -HandoffDirectory C:\SwiftSeat-Handoff
```
Enter the app consumer key at the masked prompt. The Web task uses HTTPS and secure auth cookies, server-side API key secret and gateway base URL (trailing slash required); no AWS application task role. API key is not exposed to browser scripts. Map printed Web IP to `swiftseat-web.test` in hosts. Test HTTPS browser login, organizer event creation, customer booking, ticket download, cancellation and admin account management. Cookie/data-protection/session storage is in-memory or container-local; task replacement requires re-login. No high-availability claim.

If Web stage fails after creating the gateway secret, do not delete the secret blindly; use the saved task JSON/console to register a corrected revision and launch with the same secret ARN. If actual key needs rotation, update its secret and recreate the Web task. The release deployment and acceptance scripts were executed against live AWS and Apigee on December 7–8, 2026. Results and deployment-specific configuration are documented below.


## Executed cloud release — December 7–8, 2026


### Release identification

| Item | Value |
| --- | --- |
| Integration branch | feature/87-US09/integration |
| Deployed release SHA | 7cddb789a056 |
| AWS region | us-east-1 |
| ECS cluster | swiftseat-cluster |
| API task definition | swiftseat-api:2 |
| MVC task definition | swiftseat-web:1 |
| Deployment platform | AWS ECS Fargate |
| API endpoint | https://swiftseat-api.test:8080 |
| MVC endpoint | https://swiftseat-web.test:8080 |
| Apigee gateway | https://34.120.252.179.nip.io/swiftseat/ |

### ECR release images

Both release images were built and pushed to Amazon ECR using the same committed release SHA.

| Image | SHA-256 digest |
| --- | --- |
| API | sha256:b3e04a824f58b5773871c538764d743af691c489947485340f68f9ead0463a3f |
| MVC | sha256:8d67e3f5e2ef4c0d35f96eeee0798fae2b61b138e2766cc11d9485c1c0c6dc6e |

### AWS deployment results

- Existing US04 infrastructure was reused.
- The one-off migration and seed task completed with exit code 0.
- Separate API and MVC Fargate tasks were verified in RUNNING state.
- The API liveness and readiness endpoints returned HTTP 200.
- Amazon RDS SQL Server was available and not publicly accessible.
- Cloud initialization counts were verified through CloudWatch and confirmed by the project lead.
- CloudWatch API logs showed successful database operations.
- Both direct API and gateway acceptance suites passed.

### Cloud seed verification

| Resource | Verified count |
| --- | --- |
| DynamoDB SeatInventory | 20 |
| DynamoDB SeatHolds | 10 |
| DynamoDB ActivityLogs | 10 |
| S3 poster objects | 10 |
| S3 ticket objects | 10 |
| Total S3 objects | 20 |

Counts reflect the initial seed verification. Temporary holds may expire and subsequent acceptance tests may change record counts. All initialization counts were verified through CloudWatch and confirmed by the project lead on December 8, 2026.

| RDS Table | Verified count |
|---|---:|
| Users | 10 |
| Venues | 10 |
| Events | 10 |
| TicketCategories | 10 |
| EventSeats | 20 |
| Bookings | 10 |
| Tickets | 10 |
| **Total SQL records** | 80 |

The project lead also confirmed that all four S3 Block Public Access settings are enabled and no bucket policy exists. Independent bucket privacy verification was restricted by IAM permissions.


### Apigee deployment configuration

| Item | Value |
| --- | --- |
| Google Cloud project | swiftseat-517104 |
| Environment | eval |
| Proxy | swiftseat |
| Deployed revision | 2 |
| Base path | /swiftseat |
| Backend target | https://swiftseat-api.test:8080 |
| Truststore | swiftseat-demo-ca |
| API product | SwiftSeat API Product |
| Developer application | swiftseat-web |
| Registered developers | 3 |
| NAT resource | swiftseat-nat |
| Private DNS zone | swiftseat-private |
| DNS peering | swiftseat-api-dns |

The final proxy uses the certificate hostname rather than the raw API IP. Private DNS resolves the hostname to the deployed API task IP. Strict backend TLS validation remains enabled.

If the API task is replaced and its public IP changes, update the private DNS A record and workstation hosts mapping before repeating gateway validation.

The VerifyAPIKey policy validates the x-api-key header before forwarding requests. The Remove-API-Key policy removes the consumer key while preserving JWT authorization.


### Gateway security validation

| Scenario | Expected | Actual | Result |
| --- | --- | --- | --- |
| Valid API key | 200 | 200 | PASS |
| Missing API key | 401 | 401 | PASS |
| Invalid API key | 401 | 401 | PASS |

The developer portal and API documentation were published and verified from a signed-out browser.

Apigee debug transactions also confirmed successful requests originating from the deployed MVC application during browser testing.


### Deployment troubleshooting

| Issue | Resolution |
| --- | --- |
| Windows PowerShell native command error handling | Used PowerShell 7 for release deployment |
| Apigee load balancer unhealthy backends | Corrected the instance template ENDPOINT metadata and replaced unhealthy proxy instances |
| Gateway target connection timeout | Configured Apigee NAT and coordinated exact outbound IP allowlisting with the AWS administrator |
| Backend TLS hostname mismatch | Configured private DNS and DNS peering, then deployed proxy revision 2 with the certificate hostname |
| Downloaded test script execution restriction | Unblocked the specific reviewed PowerShell script |
| Demo CA revocation information unavailable | Used curl best-effort revocation checking for health validation while retaining certificate chain and hostname checks |

### Deployment limitations

- This is an academic demonstration deployment, not a production high-availability environment.
- The API and MVC tasks use temporary public IP addresses and a private demonstration CA.
- Direct tester access remains temporarily available for authorized grading.
- Cloud storage failure injection was waived by the project lead to protect shared AWS infrastructure. Local failure and recovery testing passed.
- Full functional, concurrency, expiry and regression results are documented in [US11 Validation](US11-Validation.md).
- Final evidence collection and infrastructure cleanup are coordinated under US12.

## Evidence and acceptance matrix

| Item | Required evidence | Result |
| --- | --- | --- |
| Release source | Commit SHA, ECR tags/digests, image tests | PASS - Release SHA and both ECR image digests verified; local tests passed. |
| ECS | One running API task, separate MVC container, task definition/log groups | PASS - Separate API and MVC Fargate tasks running. API and MVC CloudWatch logs verified. MVC task definition image digest matches the ECR release image. |
| RDS | Private endpoint setting, TLS readiness, seed count >=10 per domain table | PASS - Private RDS available, HTTPS readiness passed, and all 80 SQL seed records across seven tables verified through CloudWatch and confirmed by the project lead. |
| DynamoDB | Three table counts, TTL, hold and activity checks | PASS - Initial counts of 20, 10 and 10 verified. Hold expiry and concurrency passed; SeatHolds TTL enabled using the ExpiresAt attribute. |
| S3 | Private bucket, poster/ticket objects, owner access test | PASS - 10 posters and 10 tickets verified. Ticket download and unauthorized access rejection passed; Project lead confirmed all four S3 Block Public Access settings are enabled and no bucket policy exists. Independent verification was restricted by IAM permissions. |
| Direct API | 18 required actions (GET collection/by ID, POST, PUT, PATCH, DELETE) + HEAD extras | PASS - 47/47 functional checks and 2/2 health checks. |
| Apigee | Proxy/revision, product, three developers, approved app, key policy, valid/missing/invalid key results | PASS - Revision 2 deployed, product configured, three developers registered, application approved and 3/3 API key checks passed. |
| Gateway API | Repeat direct matrix through proxy | PASS - 47/47 functional checks through Apigee. |
| MVC | 18 actions and end-to-end customer/organizer flows through gateway | PASS - 18/18 required actions and 3/3 additional HEAD checks. Customer, organizer and administrator workflows verified. |
| Portal | Public published page, API documentation in signed-out browser | PASS - Published API documentation verified in a signed-out browser. |

Capture cloud console evidence with account/login visible as required, but redact secret values, tokens, API keys, QR enrolment codes and personal information. Keep sensitive account evidence in the private submission, not a public repo. A successful seed or health check is not proof of the entire application. Do not close US09/10 before the gates pass. Capture all evidence before cleanup. US11 remains responsible for concurrency, failure, expiry, and full MVC acceptance.


## Cost and cleanup

Standalone tasks are billable until stopped. Do not stop shared resources while teammates are testing. Record exact release task ARNs, stop only those tasks, and suspend/delete the dedicated RDS and other project resources per US12 after evidence is complete. Stopped RDS retains storage costs and restarts automatically after seven days. Remove only SwiftSeat release secrets, images, security-group rules, public CA trust and hosts entries after final evidence. Do not delete the default VPC or unrelated projects. Remove the demo CA from CurrentUser Root by exact thumbprint. Apigee resources may incur independent charges; review the organization's plan before creating resources. Final cleanup and budget verification are separate acceptance requirements.
