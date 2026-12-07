param([Parameter(Mandatory=$true)][string]$GatewayUrl)
$ErrorActionPreference='Stop'
if(([uri]$GatewayUrl).Scheme -ne 'https'){throw 'HTTPS required.'}
$endpoint=$GatewayUrl.TrimEnd('/')+'/health/live'
$secure=Read-Host 'Apigee app consumer key' -AsSecureString
$ptr=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try{$key=[Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)}
function CheckKey($Label,$Headers,$Expected){
    try{$r=Invoke-WebRequest $endpoint -Headers $Headers -UseBasicParsing -TimeoutSec 30 -ErrorAction Stop;$status=[int]$r.StatusCode}
    catch{if(!$_.Exception.Response){throw};$status=[int]$_.Exception.Response.StatusCode}
    if($status -notin @($Expected)){throw "FAIL $Label returned $status; expected $Expected"}
    Write-Host "PASS $Label ($status)" -ForegroundColor Green
}
try{
    CheckKey 'Valid app key' @{'x-api-key'=$key} @(200)
    CheckKey 'Missing app key' @{} @(401,403)
    CheckKey 'Invalid app key' @{'x-api-key'='invalid-key-for-negative-test'} @(401,403)
}finally{Remove-Variable key -ErrorAction SilentlyContinue}
