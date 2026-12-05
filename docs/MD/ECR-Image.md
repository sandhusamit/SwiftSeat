# SwiftSeat API Container Image in Amazon ECR

This guide records how to identify and pull a published SwiftSeat API image. Replace the angle-bracket placeholders with values from the ECR image details before sharing a completed handoff.

## Image details

| Field | Value |
|---|---|
| AWS account ID | `<account-id>` |
| AWS region | `<region>` |
| ECR repository | `swiftseat-api` |
| Immutable image tag (tested commit SHA) | `<commit-sha>` |
| Image digest | `sha256:<digest>` |
| Image URI | `<account-id>.dkr.ecr.<region>.amazonaws.com/swiftseat-api:<commit-sha>` |

Use the full commit SHA for the immutable tag. Record the digest shown by ECR after the push. Pulling by digest pins the exact image content.

## Pull the image with PowerShell

The teammate pulling the image needs AWS credentials for an identity authorized to get an ECR login token and pull from this repository (`ecr:GetAuthorizationToken`, `ecr:BatchGetImage`, `ecr:GetDownloadUrlForLayer`, and `ecr:BatchCheckLayerAvailability`).

```powershell
$Region = "<region>"
$Registry = "<account-id>.dkr.ecr.$Region.amazonaws.com"
$Image = "$Registry/swiftseat-api@sha256:<digest>"

aws ecr get-login-password --region $Region |
  docker login --username AWS --password-stdin $Registry

docker pull $Image
```

To pull by immutable commit tag instead, set `$Image` to `"$Registry/swiftseat-api:<commit-sha>"`.

## Verify the ECR tag and digest

```powershell
$Region = "<region>"
$Version = "<commit-sha>"

aws ecr describe-images `
  --repository-name swiftseat-api `
  --image-ids imageTag=$Version `
  --region $Region `
  --query 'imageDetails[0].[imageTags[0],imageDigest,imageManifestMediaType]' `
  --output table
```

Compare the returned digest with the value in the image details table above. The image was built from the repository root with `SwiftSeat.API/Dockerfile`.

## Publishing source reference

GitHub commit or pull request: `<link-to-tested-commit-or-pr>`
