# SwiftSeat local-only extended regression. Run from repo root with Docker Compose up.
# Uses disposable synthetic records; never accesses AWS cloud. Review before execution.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$Base='http://127.0.0.1:7101'
$Password='SwiftSeatDemo!2026'
$stamp=[guid]::NewGuid().ToString('N').Substring(0,10)
$dir=Join-Path $env:TEMP "swiftseat-regression-$stamp"
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$script:passed=0
function Assert($condition,[string]$label){if(!$condition){throw "FAIL $label"};$script:passed++;Write-Host "PASS $label" -ForegroundColor Green}
function Request([string]$method,[string]$path,$body=$null,[string]$token='', [string]$baseUrl=$Base){
    $h=@{};if($token){$h.Authorization="Bearer $token"}
    $p=@{Uri="$baseUrl$path";Method=$method;Headers=$h;UseBasicParsing=$true;TimeoutSec=45;ErrorAction='Stop'}
    if($null -ne $body){$p.ContentType='application/json';$p.Body=ConvertTo-Json -InputObject $body -Compress -Depth 10}
    try{$r=Invoke-WebRequest @p;$data=$null;if($r.Content -and $r.Headers['Content-Type'] -match 'json'){$data=$r.Content|ConvertFrom-Json};return [pscustomobject]@{Status=[int]$r.StatusCode;Data=$data}}
    catch{if(!$_.Exception.Response){throw};return [pscustomobject]@{Status=[int]$_.Exception.Response.StatusCode;Data=$null}}
}
function Check([string]$label,[string]$method,[string]$path,[int]$status,$body=$null,[string]$token='', [string]$baseUrl=$Base){$r=Request $method $path $body $token $baseUrl;Assert ($r.Status -eq $status) "$label (expected $status; actual $($r.Status))";return $r.Data}
function Login([string]$email,[string]$baseUrl=$Base){$r=Request POST '/api/users/login' @{email=$email;password=$Password} '' $baseUrl;if($r.Status -ne 200){throw "Login failed for $email ($($r.Status))"};return $r.Data}
function ParallelPost([string]$path,$body,[string[]]$tokens){
    # Launch two independent PowerShell processes and synchronize their requests.
    $json=ConvertTo-Json -InputObject $body -Compress -Depth 8
    $at=[datetime]::UtcNow.AddSeconds(8).Ticks
    $jobs=@();try{
        foreach($token in $tokens){$jobs+=Start-Job -ArgumentList "$Base$path",$json,$token,$at -ScriptBlock {
            param($uri,$json,$token,$ticks)
            while([datetime]::UtcNow.Ticks -lt $ticks){Start-Sleep -Milliseconds 40}
            try{$r=Invoke-WebRequest -Uri $uri -Method POST -Headers @{Authorization="Bearer $token"} -ContentType 'application/json' -Body $json -UseBasicParsing -TimeoutSec 45 -ErrorAction Stop;[pscustomobject]@{Status=[int]$r.StatusCode;Data=($r.Content|ConvertFrom-Json)}}
            catch{if(!$_.Exception.Response){throw};[pscustomobject]@{Status=[int]$_.Exception.Response.StatusCode;Data=$null}}
        }}
        $null=Wait-Job -Job $jobs -Timeout 70
        if(@($jobs|Where-Object State -ne 'Completed').Count){throw 'Parallel request job failed or timed out.'}
        foreach($j in $jobs){Receive-Job $j -ErrorAction Stop}
    }finally{if($jobs){$jobs|Remove-Job -Force -ErrorAction SilentlyContinue}}
}
function LocalDynamo([string[]]$arguments){
    # Explicit loopback endpoint and dummy credentials. Restore the AWS session afterward.
    $names=@('AWS_PROFILE','AWS_DEFAULT_PROFILE','AWS_ACCESS_KEY_ID','AWS_SECRET_ACCESS_KEY','AWS_SESSION_TOKEN','AWS_SECURITY_TOKEN','AWS_PAGER')
    $saved=@{};foreach($n in $names){$saved[$n]=[Environment]::GetEnvironmentVariable($n,'Process')}
    try{
        foreach($n in $names){[Environment]::SetEnvironmentVariable($n,$null,'Process')}
        $env:AWS_ACCESS_KEY_ID='local';$env:AWS_SECRET_ACCESS_KEY='local';$env:AWS_PAGER=''
        $result=& aws --endpoint-url http://127.0.0.1:8000 --region us-east-1 --output json dynamodb @arguments
        if($LASTEXITCODE -ne 0){throw 'Local DynamoDB command failed'}
        if($result){return ($result -join "`n" | ConvertFrom-Json)}
    }finally{foreach($n in $names){[Environment]::SetEnvironmentVariable($n,$saved[$n],'Process')}}
}
function JsonFile($obj,[string]$name){$p=Join-Path $dir $name;[IO.File]::WriteAllText($p,(ConvertTo-Json -InputObject $obj -Depth 10 -Compress),[Text.UTF8Encoding]::new($false));return "file://$p"}
function DockerChecked([string[]]$arguments){$r=& docker @arguments;if($LASTEXITCODE -ne 0){throw "Docker operation failed: $($arguments[0])"};return $r}
function Base64Url([byte[]]$bytes){return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','-').Replace('/','_')}
$eventId=$null;$bookingId=$null;$winnerToken=$null;$org=$null;$blocked=$false;$ticketPath=$null;$expiryContainer="swiftseat-expiry-$stamp"
try{
    $provider=(DockerChecked @('exec','swiftseat-api','printenv','Storage__Provider')).Trim()
    $root=(DockerChecked @('exec','swiftseat-api','printenv','Storage__RootPath')).Trim()
    $ddb=(DockerChecked @('exec','swiftseat-api','printenv','DynamoDB__Provider')).Trim()
    if($provider -ne 'Local' -or $ddb -ne 'Local' -or $root -ne '/app/storage'){throw 'This script requires the local Compose API, not a cloud deployment.'}
    $org=(Login 'demo02@swiftseat.example').accessToken
    $org2=(Login 'demo03@swiftseat.example').accessToken
    $c1=Login 'demo04@swiftseat.example';$c2=Login 'demo05@swiftseat.example'
    $venues=@(Check 'Venue list' GET '/api/events/venues' 200)
    $v=$venues|Where-Object {$_.capacity -ge 3}|Select-Object -First 1
    if(!$v){throw 'Need a seeded venue with three seats.'}
    $start=[datetime]::UtcNow.AddDays(5)
    $event=Check 'Create disposable event' POST '/api/events' 201 @{venueId=$v.venueId;title="Regression $stamp";description='Synthetic local regression';category="Regression-$stamp";startAtUtc=$start.ToString('o');endAtUtc=$start.AddHours(2).ToString('o')} $org
    $eventId=[int]$event.eventId
    $null=Check 'Other organizer cannot edit event' PATCH "/api/events/$eventId" 403 @{title='Forbidden'} $org2
    $city=[uri]::EscapeDataString($v.city);$cat=[uri]::EscapeDataString("Regression-$stamp");$from=[uri]::EscapeDataString($start.AddMinutes(-1).ToString('o'))
    $matches=@(Check 'Combined city/category/date filters' GET "/api/events?category=$cat&city=$city&fromUtc=$from" 200)
    Assert (@($matches|Where-Object eventId -eq $eventId).Count -eq 1) 'Search includes expected event'
    $after=[uri]::EscapeDataString($start.AddDays(1).ToString('o'))
    $matches=@(Check 'Future date filter' GET "/api/events?category=$cat&fromUtc=$after" 200)
    Assert (@($matches|Where-Object eventId -eq $eventId).Count -eq 0) 'Search excludes event outside date filter'
    $null=Check 'Invalid pagination rejected' GET '/api/events?page=0' 400
    # Upload a small valid PNG and verify its exact bytes on retrieval.
    $png=Join-Path $dir 'poster.png';$download=Join-Path $dir 'download.png'
    [IO.File]::WriteAllBytes($png,[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII='))
    $status=& curl.exe -sS -o (Join-Path $dir 'upload.json') -w '%{http_code}' -H "Authorization: Bearer $org" -F "file=@$png;type=image/png" "$Base/api/events/$eventId/poster"
    Assert ($LASTEXITCODE -eq 0 -and $status -eq '200') 'Poster upload'
    $status=& curl.exe -sS -o $download -w '%{http_code}' "$Base/api/events/$eventId/poster"
    Assert ($LASTEXITCODE -eq 0 -and $status -eq '200' -and (Get-FileHash $png).Hash -eq (Get-FileHash $download).Hash) 'Poster retrieved with matching content'
    $null=Check 'Create three seats' POST "/api/events/$eventId/seats" 200 @{name='Regression';price=12.50;count=3} $org
    $seats=@(Check 'Read seat list' GET "/api/events/$eventId/seats" 200)
    $seat=[int]$seats[0].eventSeatId;$expiredSeat=[int]$seats[1].eventSeatId
    # Competing simultaneous holds: exactly one success and one conflict.
    $tokens=@($c1.accessToken,$c2.accessToken)
    $results=@(ParallelPost '/api/bookings/holds' @{eventId=$eventId;eventSeatIds=@($seat)} $tokens)
    Assert ($results.Count -eq 2 -and @($results|Where-Object Status -eq 200).Count -eq 1 -and @($results|Where-Object Status -eq 409).Count -eq 1) 'Concurrent competing holds: one success, one conflict'
    $winner=if($results[0].Status -eq 200){0}else{1};$winnerToken=$tokens[$winner]
    $hold=$results[$winner].Data
    # Two simultaneous confirmations of the same hold must return one booking ID.
    $results=@(ParallelPost '/api/bookings' @{eventId=$eventId;eventSeatIds=@($seat);holdId=$hold.holdId} @($winnerToken,$winnerToken))
    Assert ($results.Count -eq 2 -and @($results|Where-Object Status -eq 201).Count -eq 1 -and @($results|Where-Object Status -eq 200).Count -eq 1) 'Concurrent confirmations: create plus idempotent retry'
    $bookingId=[int]$results[0].Data.bookingId
    Assert ($bookingId -gt 0 -and $bookingId -eq [int]$results[1].Data.bookingId) 'Concurrent retry returns same booking'
    $b=Check 'Read confirmed booking' GET "/api/bookings/$bookingId" 200 $null $winnerToken
    Assert (@($b.tickets|Where-Object status -eq 'Active').Count -eq 1 -and [decimal]$b.totalAmount -eq 12.50) 'One active ticket and server-calculated amount'
    $tid=[int]$b.tickets[0].ticketId
    # Expire only a newly created local hold by setting its timestamp in DynamoDB Local.
    $h=Check 'Acquire expiry fixture' POST '/api/bookings/holds' 200 @{eventId=$eventId;eventSeatIds=@($expiredSeat)} $c1.accessToken
    $key=JsonFile @{EventId=@{N="$eventId"};EventSeatId=@{N="$expiredSeat"}} 'hold-key.json'
    $values=JsonFile @{':past'=@{N="$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()-5)"};':hold'=@{S=$h.holdId}} 'hold-values.json'
    $null=LocalDynamo @('update-item','--table-name','SeatHolds','--key',$key,'--update-expression','SET ExpiresAt = :past','--condition-expression','HoldId = :hold','--expression-attribute-values',$values)
    $null=Check 'Expired hold confirmation rejected' POST '/api/bookings' 409 @{eventId=$eventId;eventSeatIds=@($expiredSeat);holdId=$h.holdId} $c1.accessToken
    $h2=Check 'Expired seat can be held again' POST '/api/bookings/holds' 200 @{eventId=$eventId;eventSeatIds=@($expiredSeat)} $c2.accessToken
    $null=Check 'Release replacement hold' DELETE "/api/bookings/holds/$($h2.holdId)?eventId=$eventId&seatIds=$expiredSeat" 204 $null $c2.accessToken
    # Fault-inject only this synthetic ticket file; restore it in finally.
    $ticketPath="/app/storage/tickets/$bookingId/$tid.png"
    $null=DockerChecked @('exec','swiftseat-api','sh','-c',"test -f $ticketPath && rm $ticketPath && mkdir $ticketPath")
    $blocked=$true
    $null=Check 'Ticket retry reports unavailable storage' POST "/api/bookings/$bookingId/retry" 503 $null $winnerToken
    $b=Check 'Booking survives ticket storage failure' GET "/api/bookings/$bookingId" 200 $null $winnerToken
    Assert ($b.status -eq 'Confirmed') 'SQL confirmation survives storage failure'
    $null=DockerChecked @('exec','swiftseat-api','rmdir',$ticketPath);$blocked=$false
    $b=Check 'Retry restores ticket' POST "/api/bookings/$bookingId/retry" 200 $null $winnerToken
    Assert (@($b.tickets|Where-Object status -eq 'Active').Count -eq 1) 'Ticket retry does not duplicate metadata'
    $null=Check 'Recovered ticket download' GET "/api/bookings/$bookingId/tickets/$tid" 200 $null $winnerToken
    $activityKey=JsonFile @{UserId=@{N="$($b.userId)"};ActivityKey=@{S="TICKET#$tid"}} 'activity-key.json'
    $activity=LocalDynamo @('get-item','--table-name','ActivityLogs','--key',$activityKey,'--consistent-read')
    Assert ($activity.Item.Action.S -eq 'TicketIssued') 'DynamoDB ticket activity present after retry'
    # Use an isolated local API with a temporary known signing key for a real expired JWT test.
    # This does not change the normal API or its random development signing key.
    $jwtKey=[guid]::NewGuid().ToString('N')+[guid]::NewGuid().ToString('N')
    $null=DockerChecked @('compose','run','--rm','-d','--no-deps','--name',$expiryContainer,'-p','127.0.0.1:7111:8080','-e',"Jwt__Key=$jwtKey",'api')
    $expiryBase='http://127.0.0.1:7111';$ready=$false
    for($i=0;$i -lt 30;$i++){try{if((Request GET '/health/live' $null '' $expiryBase).Status -eq 200){$ready=$true;break}}catch{};Start-Sleep -Seconds 1}
    Assert $ready 'Isolated JWT test API started'
    $login=Login 'demo04@swiftseat.example' $expiryBase
    $uid=[int]$login.user.userId
    $null=Check 'Valid JWT control' GET "/api/users/$uid" 200 $null $login.accessToken $expiryBase
    $parts=$login.accessToken.Split('.')
    $payload=$parts[1].Replace('-','+').Replace('_','/');while($payload.Length%4){$payload+='='}
    $claims=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload))|ConvertFrom-Json
    $claims.exp=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()-60
    if($claims.PSObject.Properties['nbf']){$claims.nbf=$claims.exp-60}
    $payload=Base64Url ([Text.Encoding]::UTF8.GetBytes(($claims|ConvertTo-Json -Compress -Depth 8)))
    $unsigned="$($parts[0]).$payload";$hmac=New-Object Security.Cryptography.HMACSHA256
    try{$hmac.Key=[Text.Encoding]::UTF8.GetBytes($jwtKey);$sig=Base64Url ($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($unsigned)))}finally{$hmac.Dispose()}
    $null=Check 'Correctly signed expired JWT rejected' GET "/api/users/$uid" 401 $null "$unsigned.$sig" $expiryBase
    Write-Host "Extended regression passed: $script:passed checks. MVC and AWS still require separate evidence." -ForegroundColor Green
}finally{
    if($blocked -and $ticketPath){& docker exec swiftseat-api rmdir $ticketPath | Out-Null}
    if($bookingId -and $winnerToken){try{$null=Request POST "/api/bookings/$bookingId/retry" $null $winnerToken;$null=Request DELETE "/api/bookings/$bookingId" $null $winnerToken}catch{Write-Warning 'Disposable booking cleanup needs manual review.'}}
    if($eventId -and $org){try{$null=Request DELETE "/api/events/$eventId" $null $org}catch{Write-Warning 'Disposable event cleanup needs manual review.'}}
    & docker rm -f $expiryContainer 2>$null | Out-Null
    Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
}
