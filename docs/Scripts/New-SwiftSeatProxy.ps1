param([Parameter(Mandatory=$true)][string]$ApiIP,[string]$TrustStore='swiftseat-demo-ca',[string]$OutputPath=(Join-Path $env:LOCALAPPDATA 'SwiftSeat\swiftseat-apigee.zip'))
$ErrorActionPreference='Stop'
$address=$null
if(![Net.IPAddress]::TryParse($ApiIP,[ref]$address) -or $address.AddressFamily -ne [Net.Sockets.AddressFamily]::InterNetwork){throw 'Supply the API task public IPv4 address.'}
if($TrustStore -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid truststore name.'}
$temp=Join-Path $env:TEMP ('swiftseat-proxy-'+[guid]::NewGuid().ToString('N'))
$bundle=Join-Path $temp 'apiproxy'
foreach($dir in @('proxies','targets','policies')){New-Item -ItemType Directory -Force (Join-Path $bundle $dir)|Out-Null}
function SaveXml($Path,$Value){[IO.File]::WriteAllText((Join-Path $bundle $Path),$Value,[Text.UTF8Encoding]::new($false))}
try{
SaveXml 'swiftseat.xml' @'
<APIProxy name="swiftseat"><Description>SwiftSeat REST API gateway</Description><Policies><Policy>Verify-API-Key</Policy><Policy>Remove-API-Key</Policy></Policies><ProxyEndpoints><ProxyEndpoint>default</ProxyEndpoint></ProxyEndpoints><TargetEndpoints><TargetEndpoint>default</TargetEndpoint></TargetEndpoints></APIProxy>
'@
SaveXml 'proxies/default.xml' @'
<ProxyEndpoint name="default"><PreFlow name="PreFlow"><Request><Step><Name>Verify-API-Key</Name></Step><Step><Name>Remove-API-Key</Name></Step></Request><Response/></PreFlow><PostFlow name="PostFlow"><Request/><Response/></PostFlow><Flows/><HTTPProxyConnection><BasePath>/swiftseat</BasePath></HTTPProxyConnection><RouteRule name="default"><TargetEndpoint>default</TargetEndpoint></RouteRule></ProxyEndpoint>
'@
SaveXml 'targets/default.xml' @"
<TargetEndpoint name="default"><PreFlow name="PreFlow"><Request/><Response/></PreFlow><PostFlow name="PostFlow"><Request/><Response/></PostFlow><Flows/><HTTPTargetConnection><URL>https://${ApiIP}:8080</URL><SSLInfo><Enabled>true</Enabled><Enforce>true</Enforce><TrustStore>$TrustStore</TrustStore><CommonName>swiftseat-api.test</CommonName></SSLInfo></HTTPTargetConnection></TargetEndpoint>
"@
SaveXml 'policies/Verify-API-Key.xml' @'
<VerifyAPIKey name="Verify-API-Key" continueOnError="false" enabled="true"><DisplayName>Verify API Key</DisplayName><APIKey ref="request.header.x-api-key"/></VerifyAPIKey>
'@
SaveXml 'policies/Remove-API-Key.xml' @'
<AssignMessage name="Remove-API-Key"><Remove><Headers><Header name="x-api-key"/></Headers></Remove><IgnoreUnresolvedVariables>true</IgnoreUnresolvedVariables><AssignTo createNew="false" transport="http" type="request"/></AssignMessage>
'@
New-Item -ItemType Directory -Force (Split-Path $OutputPath -Parent) | Out-Null
Compress-Archive -Path $bundle -DestinationPath $OutputPath -Force
Write-Host "Importable Apigee proxy bundle: $OutputPath"
}finally{Remove-Item $temp -Recurse -Force}
