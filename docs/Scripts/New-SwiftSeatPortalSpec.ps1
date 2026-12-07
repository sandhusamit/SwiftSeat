param([Parameter(Mandatory=$true)][string]$GatewayUrl,[string]$OutputPath=(Join-Path $env:LOCALAPPDATA 'SwiftSeat\SwiftSeat-OpenAPI.json'))
$ErrorActionPreference='Stop'
if(([uri]$GatewayUrl).Scheme -ne 'https'){throw 'HTTPS gateway URL required.'}
$spec=Invoke-RestMethod 'http://127.0.0.1:7101/swagger/v1/swagger.json'
$spec.info.title='SwiftSeat API'
$spec.info | Add-Member -NotePropertyName description -NotePropertyValue 'Use x-api-key for every gateway request. Protected API actions additionally require Authorization: Bearer JWT from POST /api/users/login. Synthetic demo data only.' -Force
$spec | Add-Member -NotePropertyName servers -NotePropertyValue @(@{url=$GatewayUrl.TrimEnd('/')}) -Force
if(!$spec.components){$spec|Add-Member -NotePropertyName components -NotePropertyValue ([pscustomobject]@{}) -Force}
$spec.components | Add-Member -NotePropertyName securitySchemes -NotePropertyValue @{AppKey=@{type='apiKey';name='x-api-key';'in'='header'};UserJWT=@{type='http';scheme='bearer';bearerFormat='JWT'}} -Force
$spec | Add-Member -NotePropertyName security -NotePropertyValue @(@{AppKey=@()}) -Force
# Define global app key; operation descriptions explain where JWT is required. Do not publish credentials.
New-Item -ItemType Directory -Force (Split-Path $OutputPath -Parent)|Out-Null
[IO.File]::WriteAllText($OutputPath,($spec|ConvertTo-Json -Depth 100),[Text.UTF8Encoding]::new($false))
Write-Host "OpenAPI portal specification: $OutputPath"
