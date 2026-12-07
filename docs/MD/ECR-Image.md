# SwiftSeat API Container Image in Amazon ECR

This guide records how to identify and pull the published SwiftSeat API image.

## Image details

| Field | Value |
|---|---|
| AWS account ID | `890344861164` |
| AWS region | `us-east-1` |
| ECR repository | `swiftseat-api` |
| Immutable image tag (tested commit SHA) | `5c0aa3dc25df7534b878eb280ea8e6649450206c` |
| Image digest | `sha256:3a0817b73b694ba6d02be78cdb4f876946e34a454b593d996527166b82095219` |
| Image URI | `890344861164.dkr.ecr.us-east-1.amazonaws.com/swiftseat-api:5c0aa3dc25df7534b878eb280ea8e6649450206c` |

The tag is the full tested commit SHA. The ECR digest pins the exact image content. A SHA-based tag is only protected from being overwritten if tag immutability is enabled for the ECR repository. Check the repository setting with:

```powershell
aws ecr describe-repositories `
  --repository-names swiftseat-api `
  --region us-east-1 `
  --query 'repositories[0].imageTagMutability' `
  --output text
```

For immutable tags, the result should be `IMMUTABLE` (or `IMMUTABLE_WITH_EXCLUSION` with no exclusion matching this tag).

## Pull the image with PowerShell

The teammate pulling the image needs AWS credentials for an identity authorized to get an ECR login token and pull from this repository (`ecr:GetAuthorizationToken`, `ecr:BatchGetImage`, and `ecr:GetDownloadUrlForLayer`).

```powershell
$Region = "us-east-1"
$Registry = "890344861164.dkr.ecr.$Region.amazonaws.com"
$Image = "$Registry/swiftseat-api@sha256:3a0817b73b694ba6d02be78cdb4f876946e34a454b593d996527166b82095219"

aws ecr get-login-password --region $Region |
  docker login --username AWS --password-stdin $Registry

docker pull $Image
```

To pull by immutable commit tag instead, set `$Image` to `"$Registry/swiftseat-api:<commit-sha>"`.

## Verify the ECR tag and digest

```powershell
$Region = "us-east-1"
$Version = "5c0aa3dc25df7534b878eb280ea8e6649450206c"

aws ecr describe-images `
  --repository-name swiftseat-api `
  --image-ids imageTag=$Version `
  --region $Region `
  --query 'imageDetails[0].[imageTags[0],imageDigest,imageManifestMediaType]' `
  --output table
```

Compare the returned digest with the value in the image details table above. The image was built from the repository root with `SwiftSeat.API/Dockerfile`.

