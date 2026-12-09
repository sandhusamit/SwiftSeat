[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][ValidateSet('PrepareApi','Api','PrepareWeb','Web','Status')][string]$Stage,
    [string]$GatewayUrl,
    [string]$Profile = $env:AWS_PROFILE,
    [string]$HandoffDirectory,
    [string[]]$TesterCidrs = @(),
    [string[]]$GatewayCidrs = @(),
    [switch]$SeedDemo
)
$ErrorActionPreference='Stop'
if ($Profile) { $env:AWS_PROFILE=$Profile }
$env:AWS_DEFAULT_REGION='us-east-1'
$env:AWS_PAGER=''
$Region='us-east-1'
$Cluster='swiftseat-cluster'
function AwsJson([string[]]$Arguments) {
    $result = & aws @Arguments --region $Region --output json
    if ($LASTEXITCODE -ne 0) { throw "AWS operation failed: $($Arguments[0..1] -join ' ')" }
    if ($result) { return ($result -join "`n" | ConvertFrom-Json) }
}
function NativeCheck([string]$Message) { if ($LASTEXITCODE -ne 0) { throw $Message } }
function WriteJson($Object,[string]$Path) { [IO.File]::WriteAllText($Path,($Object | ConvertTo-Json -Depth 30),[Text.UTF8Encoding]::new($false)) }
function NewRandom { $bytes=New-Object byte[] 48; $rng=[Security.Cryptography.RandomNumberGenerator]::Create(); try{$rng.GetBytes($bytes)}finally{$rng.Dispose()}; [Convert]::ToBase64String($bytes) }
function PlainPrompt([string]$Label) { $secure=Read-Host $Label -AsSecureString; $ptr=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure); try{[Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)} }
function GetSecretMetadata([string]$Name) {
    $raw = & aws secretsmanager describe-secret --secret-id $Name --region $Region --output json 2>$null
    if ($LASTEXITCODE -eq 0) { return ($raw -join "`n" | ConvertFrom-Json) }
    return $null
}
function CreateSecret([string]$Name,$Value) {
    # Secret values go to a short-lived local file, never CLI arguments or Git.
    $file=Join-Path $State ([guid]::NewGuid().ToString('N')+'.tmp')
    try { WriteJson $Value $file; (AwsJson @('secretsmanager','create-secret','--name',$Name,'--secret-string',"file://$file",'--tags','Key=Project,Value=SwiftSeat')).ARN }
    finally { Remove-Item $file -Force -ErrorAction SilentlyContinue }
}
function EnvVar($Name,$Value){@{name=$Name;value=[string]$Value}}
function SecretVar($Name,$Arn,$Key){@{name=$Name;valueFrom="${Arn}:${Key}::"}}
function GetTasks([string]$Family){ @( (AwsJson @('ecs','list-tasks','--cluster',$Cluster,'--family',$Family,'--desired-status','RUNNING')).taskArns | Where-Object {$_}) }
function RegisterTask($Family,$Container,$Image,$Environment,$Secrets,[string]$AppRole=''){
    $definition=@{family=$Family;networkMode='awsvpc';requiresCompatibilities=@('FARGATE');cpu='512';memory='1024';executionRoleArn=$ExecutionRole;runtimePlatform=@{operatingSystemFamily='LINUX';cpuArchitecture='X86_64'};containerDefinitions=@(@{name=$Container;image=$Image;essential=$true;portMappings=@(@{containerPort=8080;protocol='tcp'});environment=@($Environment);secrets=@($Secrets);logConfiguration=@{logDriver='awslogs';options=@{'awslogs-group'="/ecs/$Container";'awslogs-region'=$Region;'awslogs-stream-prefix'='ecs'}}})}
    if($AppRole){$definition.taskRoleArn=$AppRole}
    $file=Join-Path $State "$Family-task.json"; WriteJson $definition $file
    (AwsJson @('ecs','register-task-definition','--cli-input-json',"file://$file")).taskDefinition.taskDefinitionArn
}
function LaunchTask([string]$Definition,[string]$SecurityGroup,[string]$Container,[string]$Command=''){
    $request=@{cluster=$Cluster;taskDefinition=$Definition;launchType='FARGATE';platformVersion='LATEST';count=1;networkConfiguration=@{awsvpcConfiguration=@{subnets=@($Subnets);securityGroups=@($SecurityGroup);assignPublicIp='ENABLED'}}}
    if($Command){$request.overrides=@{containerOverrides=@(@{name=$Container;command=@($Command)})}}
    $file=Join-Path $State 'run-task.json';WriteJson $request $file
    $result=AwsJson @('ecs','run-task','--cli-input-json',"file://$file")
    if($result.failures.Count -gt 0 -or !$result.tasks[0].taskArn){throw "ECS refused task launch: $($result.failures | ConvertTo-Json -Compress)"}
    $result.tasks[0].taskArn
}
function PublicIP([string]$Task){
    $details=AwsJson @('ecs','describe-tasks','--cluster',$Cluster,'--tasks',$Task)
    $eni=@($details.tasks[0].attachments | ForEach-Object {$_.details} | Where-Object {$_.name -eq 'networkInterfaceId'})[0].value
    if(!$eni){throw 'No task network interface found.'}
    (AwsJson @('ec2','describe-network-interfaces','--network-interface-ids',$eni)).NetworkInterfaces[0].Association.PublicIp
}
function AllowTester([string]$Group,[string]$Cidr){
    # Never allow all Internet traffic. Existing ingress is not removed.
    if($Cidr -notmatch '^\d{1,3}(\.\d{1,3}){3}/\d{1,2}$' -or $Cidr.EndsWith('/0')){throw "Unsafe or invalid IPv4 CIDR: $Cidr"}
    $existing=(AwsJson @('ec2','describe-security-groups','--group-ids',$Group)).SecurityGroups[0].IpPermissions
    foreach($rule in $existing){if($rule.IpProtocol -eq '-1' -or ($rule.IpProtocol -eq 'tcp' -and $rule.FromPort -le 8080 -and $rule.ToPort -ge 8080)){if(@($rule.IpRanges|Where-Object {$_.CidrIp -eq '0.0.0.0/0'}).Count -or @($rule.Ipv6Ranges|Where-Object {$_.CidrIpv6 -eq '::/0'}).Count){throw 'Public unrestricted ingress detected. Review the security group before release.'}}}
    if(@($existing | Where-Object {$_.IpProtocol -eq 'tcp' -and $_.FromPort -eq 8080 -and $_.ToPort -eq 8080} | ForEach-Object {$_.IpRanges} | Where-Object {$_.CidrIp -eq $Cidr}).Count -eq 0){
        $null=AwsJson @('ec2','authorize-security-group-ingress','--group-id',$Group,'--protocol','tcp','--port','8080','--cidr',$Cidr)
    }
}
# Read-only preflight / resource discovery. No new VPC, databases, tables or buckets.
$Identity=AwsJson @('sts','get-caller-identity')
$Account=$Identity.Account
if($Identity.Arn -like '*:root'){throw 'Use named non-root IAM credentials.'}
if($Account -ne '812704795451'){throw 'Wrong AWS account. Check the swiftseat profile.'}
if($Stage -eq 'Status'){
    $r=(AwsJson @('rds','describe-db-instances','--db-instance-identifier','swiftseat-db')).DBInstances[0]
    $r | Select-Object DBInstanceIdentifier,DBInstanceStatus,PubliclyAccessible,StorageEncrypted
    $tasks=(AwsJson @('ecs','list-tasks','--cluster',$Cluster)).taskArns
    if($tasks){(AwsJson (@('ecs','describe-tasks','--cluster',$Cluster,'--tasks')+@($tasks))).tasks | Select-Object taskArn,lastStatus,taskDefinitionArn}
    return
}
$Repo=(git rev-parse --show-toplevel).Trim();NativeCheck 'Run from the repository.'
Set-Location $Repo
if(git status --porcelain --untracked-files=no){throw 'Commit or reconcile tracked changes before making a release.'}
$Sha=(git rev-parse --short=12 HEAD).Trim();NativeCheck 'Cannot identify release commit.'
$State=Join-Path $env:LOCALAPPDATA "SwiftSeat\release-$Sha"
New-Item -ItemType Directory -Force $State | Out-Null
$Registry="$Account.dkr.ecr.$Region.amazonaws.com"
$Vpc=(AwsJson @('ec2','describe-vpcs','--filters','Name=isDefault,Values=true')).Vpcs[0].VpcId
$Subnets=@((AwsJson @('ec2','describe-subnets','--filters',"Name=vpc-id,Values=$Vpc",'Name=map-public-ip-on-launch,Values=true')).Subnets | Select-Object -ExpandProperty SubnetId)
if(!$Subnets){throw 'No default public subnets found.'}
$Groups=(AwsJson @('ec2','describe-security-groups','--filters',"Name=vpc-id,Values=$Vpc",'Name=group-name,Values=swiftseat-api-sg,swiftseat-web-sg')).SecurityGroups
$ApiSG=($Groups | Where-Object GroupName -eq 'swiftseat-api-sg').GroupId
$WebSG=($Groups | Where-Object GroupName -eq 'swiftseat-web-sg').GroupId
if(!$ApiSG -or !$WebSG){throw 'SwiftSeat security groups missing.'}
$ExecutionRole=(AwsJson @('iam','get-role','--role-name','swiftseat-ecs-execution-role')).Role.Arn
$TaskRole=(AwsJson @('iam','get-role','--role-name','swiftseat-ecs-task-role')).Role.Arn
$Rds=(AwsJson @('rds','describe-db-instances','--db-instance-identifier','swiftseat-db')).DBInstances[0]
if($Rds.PubliclyAccessible){throw 'RDS must remain private.'}
if($Rds.DBInstanceStatus -ne 'available'){throw "RDS status is $($Rds.DBInstanceStatus). Start it if stopped, then retry when available."}
$DbSecret=$Rds.MasterUserSecret.SecretArn
if(!$DbSecret){throw 'RDS managed secret missing.'}
$TesterCIDR=((Invoke-RestMethod 'https://checkip.amazonaws.com').Trim())+'/32'
$RuntimeName="swiftseat/release-$Sha/runtime";$SeedName="swiftseat/release-$Sha/seed";$WebName="swiftseat/release-$Sha/gateway"
$Runtime=$null
if($Stage -in @('PrepareApi','PrepareWeb')){$Runtime=GetSecretMetadata $RuntimeName}
if($Stage -in @('PrepareApi','Api')){
    if($Stage -eq 'PrepareApi'){
    foreach($table in @('SeatInventory','SeatHolds','ActivityLogs')){if((AwsJson @('dynamodb','describe-table','--table-name',$table)).Table.TableStatus -ne 'ACTIVE'){throw "Table $table is not active."}}
    $ttl=(AwsJson @('dynamodb','describe-time-to-live','--table-name','SeatHolds')).TimeToLiveDescription
    if($ttl.TimeToLiveStatus -ne 'ENABLED' -or $ttl.AttributeName -ne 'ExpiresAt'){throw 'SeatHolds TTL not enabled on ExpiresAt.'}
    $block=(AwsJson @('s3api','get-public-access-block','--bucket',"swiftseat-storage-$Account")).PublicAccessBlockConfiguration
    if(!$block.BlockPublicAcls -or !$block.IgnorePublicAcls -or !$block.BlockPublicPolicy -or !$block.RestrictPublicBuckets){throw 'S3 public-access block must be fully enabled.'}
    AllowTester $ApiSG $TesterCIDR
    foreach($cidr in $TesterCidrs){AllowTester $ApiSG $cidr;AllowTester $WebSG $cidr}
    foreach($cidr in $GatewayCidrs){AllowTester $ApiSG $cidr}
    if(!$Runtime){
        # Create a short-lived demo CA and server certificate. Only public CA is distributed.
        $ca=New-SelfSignedCertificate -Type Custom -Subject "CN=SwiftSeat Demo CA $Sha" -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 -KeyUsage CertSign,CRLSign,DigitalSignature -TextExtension @('2.5.29.19={critical}{text}ca=1&pathlength=0') -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddDays(14)
        $leaf=New-SelfSignedCertificate -Type SSLServerAuthentication -DnsName 'swiftseat-api.test','swiftseat-web.test' -Signer $ca -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 -KeyExportPolicy Exportable -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddDays(13)
        $pfxFile=Join-Path $State 'server.pfx';$pfxPass=NewRandom
        try{
            $null=Export-PfxCertificate -Cert $leaf -FilePath $pfxFile -Password (ConvertTo-SecureString $pfxPass -AsPlainText -Force) -ChainOption EndEntityCertOnly
            $cer=Join-Path $State 'SwiftSeat-Demo-CA.cer';$null=Export-Certificate -Cert $ca -FilePath $cer
            $pem="-----BEGIN CERTIFICATE-----`n"+[Convert]::ToBase64String([IO.File]::ReadAllBytes($cer),[Base64FormattingOptions]::InsertLineBreaks)+"`n-----END CERTIFICATE-----`n"
            [IO.File]::WriteAllText((Join-Path $State 'SwiftSeat-Demo-CA.pem'),$pem,[Text.Encoding]::ASCII)
            $runtimeArn=CreateSecret $RuntimeName @{jwt=(NewRandom);pfx=[Convert]::ToBase64String([IO.File]::ReadAllBytes($pfxFile));pfxPassword=$pfxPass}
        } finally {Remove-Item $pfxFile -Force -ErrorAction SilentlyContinue;Remove-Item "Cert:\CurrentUser\My\$($leaf.Thumbprint)" -DeleteKey -ErrorAction SilentlyContinue;Remove-Item "Cert:\CurrentUser\My\$($ca.Thumbprint)" -DeleteKey -ErrorAction SilentlyContinue}
    }else{$runtimeArn=$Runtime.ARN;if(!(Test-Path (Join-Path $State 'SwiftSeat-Demo-CA.cer'))){throw 'Existing release secret found but local public CA is missing. Recover the public CA or use a new release commit; do not rotate blindly.'}}
    $seedArn=$null
    if($SeedDemo){
        $seed=GetSecretMetadata $SeedName
        if($seed){$seedArn=$seed.ARN}else{$password=PlainPrompt 'Enter a NEW private demo-only password (16+ characters; remember it for tests)';if($password.Length -lt 16){throw 'Password too short.'};$seedArn=CreateSecret $SeedName @{password=$password};Remove-Variable password}
    }
    # Keep the execution role limited to the exact release secrets and the RDS secret.
    $arns=@($DbSecret,$runtimeArn);if($seedArn){$arns+=$seedArn}
    $policy=@{Version='2012-10-17';Statement=@(@{Effect='Allow';Action='secretsmanager:GetSecretValue';Resource=$arns})}
    $file=Join-Path $State 'release-secret-policy.json';WriteJson $policy $file
    $null=AwsJson @('iam','put-role-policy','--role-name','swiftseat-ecs-execution-role','--policy-name','SwiftSeatReleaseSecrets','--policy-document',"file://$file")
    WriteJson @{sha=$Sha;runtimeArn=$runtimeArn;seedArn=$seedArn} (Join-Path $State 'admin-api.json')
    Write-Host "Share ONLY admin-api.json and the two public CA files from $State with Dray, plus the demo password privately."
    return
    }
    if((GetTasks 'swiftseat-api').Count -gt 0 -or (GetTasks 'swiftseat-release-seed').Count -gt 0){throw 'Coordinate and stop old API/seed task before launch.'}
    if(!$HandoffDirectory){throw 'Specify -HandoffDirectory containing admin-api.json and public CA files.'}
    $prep=Get-Content (Join-Path $HandoffDirectory 'admin-api.json') -Raw | ConvertFrom-Json
    if($prep.sha -ne $Sha){throw 'Admin preparation commit differs from release commit.'}
    $runtimeArn=$prep.runtimeArn;$seedArn=$prep.seedArn
    if($SeedDemo -and !$seedArn){throw 'Administrator must prepare seed secret first.'}
    foreach($name in @('SwiftSeat-Demo-CA.cer','SwiftSeat-Demo-CA.pem')){Copy-Item (Join-Path $HandoffDirectory $name) $State -Force}
    # Build from a committed snapshot (not untracked local files or .env).
    $archive=Join-Path $State 'source.zip';$context=Join-Path $State 'source'
    if(Test-Path $context){Remove-Item $context -Recurse -Force}
    git archive --format=zip --output=$archive HEAD;NativeCheck 'git archive failed'
    Expand-Archive $archive $context -Force
    $dockerConfigDir = if ($env:DOCKER_CONFIG) {
    $env:DOCKER_CONFIG
} else {
    "$env:USERPROFILE\.docker"
}

$dockerConfigPath = Join-Path $dockerConfigDir 'config.json'
$dockerConfig = $null

if (Test-Path -LiteralPath $dockerConfigPath) {
    $dockerConfig = Get-Content -LiteralPath $dockerConfigPath -Raw | ConvertFrom-Json
}

if ($dockerConfig.credHelpers -and $dockerConfig.credHelpers.$Registry -eq 'ecr-login') {
    Write-Host 'Using Amazon ECR credential helper.'
} else {
    aws ecr get-login-password --region $Region | docker login --username AWS --password-stdin $Registry
    NativeCheck 'ECR login failed'
}
    $digests=@{}
    foreach($kind in @('api','web')){
        $dockerfile=if($kind -eq 'api'){'docs/Deployment/Dockerfile.API'}else{'SwiftSeat.Web/Dockerfile'}
        $image="${Registry}/swiftseat/${kind}:$Sha"
        $existing=& aws ecr describe-images --repository-name "swiftseat/$kind" --image-ids "imageTag=$Sha" --query 'imageDetails[0].imageDigest' --output text --region $Region 2>$null
        if($LASTEXITCODE -eq 0 -and $existing -and $existing -ne 'None'){$digest=$existing}else{
            docker build --platform linux/amd64 -f (Join-Path $context $dockerfile) -t $image $context;NativeCheck "$kind build failed"
            docker push $image;NativeCheck "$kind push failed"
            $digest=(AwsJson @('ecr','describe-images','--repository-name',"swiftseat/$kind",'--image-ids',"imageTag=$Sha")).imageDetails[0].imageDigest
        }
        $digests[$kind]="${Registry}/swiftseat/$kind@$digest"
    }
    $apiEnv=@((EnvVar 'ASPNETCORE_ENVIRONMENT' 'Production'),(EnvVar 'HttpsRedirection__Enabled' 'false'),(EnvVar 'Database__Host' $Rds.Endpoint.Address),(EnvVar 'DynamoDB__Provider' 'AWS'),(EnvVar 'DynamoDB__Region' $Region),(EnvVar 'Storage__Provider' 'AWS'),(EnvVar 'Storage__Region' $Region),(EnvVar 'Storage__BucketName' "swiftseat-storage-$Account"))
    $apiSecrets=@((SecretVar 'Database__Username' $DbSecret 'username'),(SecretVar 'Database__Password' $DbSecret 'password'),(SecretVar 'Jwt__Key' $runtimeArn 'jwt'),(SecretVar 'DemoTls__PfxBase64' $runtimeArn 'pfx'),(SecretVar 'DemoTls__Password' $runtimeArn 'pfxPassword'))
    # One-off migration/seed task exits before the single API task is launched.
    $seedEnv=@($apiEnv);$seedSecrets=@($apiSecrets);$command='--migrate'
    if($SeedDemo){$seedEnv+=EnvVar 'CloudSeed__Enabled' 'true';$seedSecrets+=SecretVar 'CloudSeed__Password' $seedArn 'password';$command='--seed-cloud'}
    $seedDef=RegisterTask 'swiftseat-release-seed' 'swiftseat-api' $digests.api $seedEnv $seedSecrets $TaskRole
    $seedTask=LaunchTask $seedDef $ApiSG 'swiftseat-api' $command
    Write-Host "Migration/seed task: $seedTask"
    aws ecs wait tasks-stopped --cluster $Cluster --tasks $seedTask --region $Region;NativeCheck 'Seed waiter failed; inspect ECS task status.'
    $stopped=(AwsJson @('ecs','describe-tasks','--cluster',$Cluster,'--tasks',$seedTask)).tasks[0]
    $logStream='ecs/swiftseat-api/'+($seedTask.Split('/')[-1]);aws logs get-log-events --log-group-name /ecs/swiftseat-api --log-stream-name $logStream --query 'events[].message' --output text --region $Region
    if($null -eq $stopped.containers[0].exitCode -or $stopped.containers[0].exitCode -ne 0){throw "Migration/seed failed: $($stopped.stoppedReason)"}
    $apiDef=RegisterTask 'swiftseat-api' 'swiftseat-api' $digests.api $apiEnv $apiSecrets $TaskRole
    $apiTask=LaunchTask $apiDef $ApiSG 'swiftseat-api'
    Write-Host "Release API task: $apiTask"
    aws ecs wait tasks-running --cluster $Cluster --tasks $apiTask --region $Region;NativeCheck 'API task did not start.'
    $ip=PublicIP $apiTask
    WriteJson @{sha=$Sha;apiTask=$apiTask;apiIp=$ip;apiDefinition=$apiDef;seedTask=$seedTask;images=$digests;runtimeArn=$runtimeArn;seedArn=$seedArn} (Join-Path $State 'release.json')
    Write-Host "API IP: $ip | TLS port 8080 | hostname swiftseat-api.test"
    Write-Host "Public CA and release metadata: $State"
    Write-Host 'Next: trust the demo CA locally, configure approved gateway egress CIDRs, then set up Apigee TLS and Verify API Key.'
}else{
    if((GetTasks 'swiftseat-web').Count -gt 0){throw 'A SwiftSeat Web task is already active. Coordinate before stopping/replacing it.'}
    if(!$GatewayUrl -or ([uri]$GatewayUrl).Scheme -ne 'https'){throw 'Supply the HTTPS Apigee base URL with trailing slash, e.g. https://HOST/swiftseat/.'}
    $GatewayUrl=$GatewayUrl.TrimEnd('/')+'/'
    if($Stage -eq 'PrepareWeb'){
    $release=Get-Content (Join-Path $State 'admin-api.json') -Raw | ConvertFrom-Json
    if(!$Runtime){throw 'Release runtime secret missing. Run Api stage first.'}
    AllowTester $WebSG $TesterCIDR
    foreach($cidr in $TesterCidrs){AllowTester $WebSG $cidr}
    $key=PlainPrompt 'Paste the Apigee app consumer key (not the consumer secret)'
    if(!$key){throw 'API key required.'}
    $existing=GetSecretMetadata $WebName
    if($existing){throw 'Gateway secret already exists; verify its key before retrying.'}
    $webArn=CreateSecret $WebName @{apiKey=$key};Remove-Variable key
    $arns=@($DbSecret,$Runtime.ARN,$webArn);if($release.seedArn){$arns+=$release.seedArn}
    $policy=@{Version='2012-10-17';Statement=@(@{Effect='Allow';Action='secretsmanager:GetSecretValue';Resource=$arns})}
    $file=Join-Path $State 'release-secret-policy.json';WriteJson $policy $file
    $null=AwsJson @('iam','put-role-policy','--role-name','swiftseat-ecs-execution-role','--policy-name','SwiftSeatReleaseSecrets','--policy-document',"file://$file")
    WriteJson @{sha=$Sha;webArn=$webArn;runtimeArn=$Runtime.ARN;gateway=$GatewayUrl} (Join-Path $State 'admin-web.json')
    Write-Host "Share ONLY admin-web.json from $State with Dray."
    return
    }
    if(!$HandoffDirectory){throw 'Specify -HandoffDirectory containing admin-web.json.'}
    $prep=Get-Content (Join-Path $HandoffDirectory 'admin-web.json') -Raw | ConvertFrom-Json
    if($prep.sha -ne $Sha -or $prep.gateway -ne $GatewayUrl){throw 'Release commit or gateway differs from admin preparation.'}
    $webArn=$prep.webArn;$Runtime=@{ARN=$prep.runtimeArn}
    $release=Get-Content (Join-Path $State 'release.json') -Raw | ConvertFrom-Json
    $envs=@((EnvVar 'ASPNETCORE_ENVIRONMENT' 'Production'),(EnvVar 'HttpsRedirection__Enabled' 'false'),(EnvVar 'ApiSettings__BaseUrl' $GatewayUrl),(EnvVar 'ApiSettings__TimeoutSeconds' '30'))
    $secrets=@((SecretVar 'ApiSettings__ApiKey' $webArn 'apiKey'),(SecretVar 'DemoTls__PfxBase64' $Runtime.ARN 'pfx'),(SecretVar 'DemoTls__Password' $Runtime.ARN 'pfxPassword'))
    $definition=RegisterTask 'swiftseat-web' 'swiftseat-web' $release.images.web $envs $secrets
    $task=LaunchTask $definition $WebSG 'swiftseat-web'
    aws ecs wait tasks-running --cluster $Cluster --tasks $task --region $Region;NativeCheck 'Web task did not start.'
    $ip=PublicIP $task
    WriteJson @{task=$task;ip=$ip;definition=$definition;gateway=$GatewayUrl} (Join-Path $State 'web-release.json')
    Write-Host "Web IP: $ip | https://swiftseat-web.test:8080 (map hostname in hosts file)"
}
