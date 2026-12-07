# US09–US10 — Cloud release runbook (candidate)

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

If Web stage fails after creating the gateway secret, do not delete the secret blindly; use the saved task JSON/console to register a corrected revision and launch with the same secret ARN. If actual key needs rotation, update its secret and recreate the Web task. Scripts have not been executed against live AWS/Apigee.

## Evidence and acceptance matrix

| Item | Required evidence | Result |
|---|---|---|
| Release source | Commit SHA, ECR tags/digests, image tests | Pending |
| ECS | One running API task, separate MVC container, task definition/log groups | Pending |
| RDS | Private endpoint setting, TLS readiness, seed count >=10 per domain table | Pending |
| DynamoDB | Three table counts, TTL, hold and activity checks | Pending |
| S3 | Private bucket, poster/ticket objects, owner access test | Pending |
| Direct API | 18 required actions (GET collection/by ID, POST, PUT, PATCH, DELETE) + HEAD extras | Pending |
| Apigee | Proxy/revision, product, three developers, approved app, key policy, valid/missing/invalid key results | Pending |
| Gateway API | Repeat direct matrix through proxy | Pending |
| MVC | 18 actions and end-to-end customer/organizer flows through gateway | Pending |
| Portal | Public published page, API documentation in signed-out browser | Pending |

Capture cloud console evidence with account/login visible as required, but redact secret values, tokens, API keys, QR enrolment codes and personal information. Keep sensitive account evidence in the private submission, not a public repo. A successful seed or health check is not proof of the entire application. Do not close US09/10 before the gates pass. Capture all evidence before cleanup. US11 remains responsible for concurrency, failure, expiry, and full MVC acceptance.

## Cost and cleanup

Standalone tasks are billable until stopped. Do not stop shared resources while teammates are testing. Record exact release task ARNs, stop only those tasks, and suspend/delete the dedicated RDS and other project resources per US12 after evidence is complete. Stopped RDS retains storage costs and restarts automatically after seven days. Remove only SwiftSeat release secrets, images, security-group rules, public CA trust and hosts entries after final evidence. Do not delete the default VPC or unrelated projects. Remove the demo CA from CurrentUser Root by exact thumbprint. Apigee resources may incur independent charges; review the organization's plan before creating resources. Final cleanup and budget verification are separate acceptance requirements.
