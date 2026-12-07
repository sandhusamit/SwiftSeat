param([switch]$UsersOnly,[string]$Base='http://localhost:7101',[switch]$Gateway)
# For cloud endpoints use TLS with a trusted certificate; never bypass certificate checks.
$Base=$Base.TrimEnd('/')
if($Base -notmatch '^http://(localhost|127\.0\.0\.1)(:|$)' -and ([uri]$Base).Scheme -ne 'https'){throw 'Cloud tests require HTTPS.'}
function ReadPrivate($Prompt){$s=Read-Host $Prompt -AsSecureString;$p=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($s);try{[Runtime.InteropServices.Marshal]::PtrToStringBSTR($p)}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($p)}}
$apiKey=$null
if($Gateway){$apiKey=ReadPrivate 'Apigee app consumer key'}
$ErrorActionPreference='Stop'
$stamp=[guid]::NewGuid().ToString('N').Substring(0,10)
# Synthetic demo accounts only. Use the authorized SwiftSeat release endpoint.
if($Base -match '^http://(localhost|127\.0\.0\.1)(:|$)'){$demoPassword='SwiftSeatDemo!2026'}else{$demoPassword=ReadPrivate 'Private cloud demo password'}
$testPassword='TestAccount!'+[guid]::NewGuid().ToString('N')
function Check($label,$method,$path,$expected,$body=$null,$token=$null) {
    $headers=@{}; if($apiKey){$headers['x-api-key']=$apiKey}; if($token){$headers.Authorization="Bearer $token"}
    $request=@{Uri="$Base$path";Method=$method;Headers=$headers;UseBasicParsing=$true;TimeoutSec=60;ErrorAction='Stop'}
    if($null -ne $body){$request.ContentType='application/json';$request.Body=ConvertTo-Json -InputObject $body -Depth 8 -Compress}
    $result=$null
    try{$r=Invoke-WebRequest @request;$status=[int]$r.StatusCode;if($r.Content -and $r.Headers['Content-Type'] -match 'json'){$result=$r.Content|ConvertFrom-Json}}
    catch{if(!$_.Exception.Response){throw};$status=[int]$_.Exception.Response.StatusCode}
    if($status -notin @($expected)){throw "FAIL $label expected $expected got $status"}
    Write-Host "PASS $label ($status)" -ForegroundColor Green
    return $result
}
$admin=(Check 'Admin login' POST '/api/users/login' 200 @{email='demo01@swiftseat.example';password=$demoPassword}).accessToken
$organizer=(Check 'Organizer login' POST '/api/users/login' 200 @{email='demo02@swiftseat.example';password=$demoPassword}).accessToken
$other=(Check 'Second customer login' POST '/api/users/login' 200 @{email='demo04@swiftseat.example';password=$demoPassword}).accessToken
$email="acceptance-$stamp@swiftseat.example"
$user=Check 'Users POST' POST '/api/users' 201 @{fullName='Acceptance Customer';email=$email;password=$testPassword;role='Admin'}
if($user.role -ne 'Customer' -or $user.PSObject.Properties.Name -contains 'passwordHash'){throw 'Role escalation or password hash exposed'}
$null=Check 'Duplicate email' POST '/api/users' 409 @{fullName='Duplicate';email=$email;password=$testPassword}
$null=Check 'Wrong password' POST '/api/users/login' 401 @{email=$email;password='WrongPassword!2026'}
$customer=(Check 'Customer login' POST '/api/users/login' 200 @{email=$email;password=$testPassword}).accessToken
$uid=$user.userId
$null=Check 'Users GET all' GET '/api/users' 200 $null $admin
$null=Check 'Users GET id' GET "/api/users/$uid" 200 $null $customer
$null=Check 'Users HEAD' HEAD "/api/users/$uid" 200 $null $customer
$null=Check 'Users GET foreign' GET "/api/users/$uid" 403 $null $other
$null=Check 'Users list forbidden' GET '/api/users' 403 $null $customer
$null=Check 'Users invalid JWT' GET "/api/users/$uid" 401 $null 'invalid-token'
$null=Check 'Users unauthenticated' GET "/api/users/$uid" 401
$null=Check 'Users role escalation forbidden' PATCH "/api/users/$uid/role" 403 @{role='Admin'} $customer
$null=Check 'Users PUT' PUT "/api/users/$uid" 200 @{fullName='Acceptance Revised';email=$email} $customer
$null=Check 'Users PATCH' PATCH "/api/users/$uid" 200 @{fullName='Acceptance Updated'} $customer
if(!$UsersOnly){
    $venues=@(Check 'Venues' GET '/api/events/venues' 200)
    $v=$venues[0];if(!$v){throw 'No seeded venues'}
    $eventBody=@{venueId=$v.venueId;title="Acceptance $stamp";description='Release acceptance test';category='Acceptance';startAtUtc=[datetime]::UtcNow.AddDays(3).ToString('o');endAtUtc=[datetime]::UtcNow.AddDays(3).AddHours(2).ToString('o')}
    $null=Check 'Events customer cannot create' POST '/api/events' 403 $eventBody $customer
    $e=Check 'Events POST' POST '/api/events' 201 $eventBody $organizer;$eid=$e.eventId
    $null=Check 'Events GET list' GET '/api/events?category=Acceptance' 200
    $null=Check 'Events GET id' GET "/api/events/$eid" 200
    $null=Check 'Events HEAD' HEAD "/api/events/$eid" 200
    $eventBody.title="Acceptance revised $stamp"
    $null=Check 'Events PUT' PUT "/api/events/$eid" 200 $eventBody $organizer
    $null=Check 'Events PATCH' PATCH "/api/events/$eid" 200 @{title="Acceptance updated $stamp"} $organizer
    $null=Check 'Events capacity rejection' POST "/api/events/$eid/seats" 400 @{name='Too many';price=5;count=501} $organizer
    $null=Check 'Events setup seats' POST "/api/events/$eid/seats" 200 @{name='Standard';price=12.5;count=4} $organizer
    $seats=@(Check 'Events seat availability' GET "/api/events/$eid/seats" 200)
    $sid=$seats[0].eventSeatId;$sid2=$seats[1].eventSeatId
    $h=Check 'Hold acquire' POST '/api/bookings/holds' 200 @{eventId=$eid;eventSeatIds=@($sid)} $customer
    $null=Check 'Competing hold rejected' POST '/api/bookings/holds' 409 @{eventId=$eid;eventSeatIds=@($sid)} $other
    $body=@{eventId=$eid;eventSeatIds=@($sid);holdId=$h.holdId}
    $null=Check 'Foreign hold confirmation rejected' POST '/api/bookings' 409 $body $other
    $b=Check 'Bookings POST' POST '/api/bookings' 201 $body $customer;$bid=$b.bookingId
    $retry=Check 'Booking retry' POST '/api/bookings' 200 $body $customer;if($retry.bookingId -ne $bid){throw 'Duplicate booking created'}
    $null=Check 'Bookings GET all' GET '/api/bookings' 200 $null $customer
    $null=Check 'Bookings GET id' GET "/api/bookings/$bid" 200 $null $customer
    $null=Check 'Bookings HEAD' HEAD "/api/bookings/$bid" 200 $null $customer
    $null=Check 'Bookings foreign denied' GET "/api/bookings/$bid" 403 $null $other
    $tid=$b.tickets[0].ticketId
    $null=Check 'Ticket private access denied' GET "/api/bookings/$bid/tickets/$tid" 403 $null $other
    $null=Check 'Ticket download' GET "/api/bookings/$bid/tickets/$tid" 200 $null $customer
    $h2=Check 'Replacement hold' POST '/api/bookings/holds' 200 @{eventId=$eid;eventSeatIds=@($sid2)} $customer
    $null=Check 'Bookings PUT' PUT "/api/bookings/$bid" 200 @{eventSeatIds=@($sid2);holdId=$h2.holdId} $customer
    $null=Check 'Events cannot cancel sold event' DELETE "/api/events/$eid" 409 $null $organizer
    $null=Check 'Bookings PATCH' PATCH "/api/bookings/$bid" 204 @{status='Cancelled'} $customer
    $null=Check 'Bookings DELETE' DELETE "/api/bookings/$bid" 204 $null $customer
    $null=Check 'Events DELETE' DELETE "/api/events/$eid" 204 $null $organizer
}
$null=Check 'Users DELETE' DELETE "/api/users/$uid" 204 $null $customer
$null=Check 'Deactivated JWT rejected' GET "/api/users/$uid" 401 $null $customer
Write-Host 'Selected API acceptance checks passed for the specified endpoint. MVC and concurrent/failure/expiry tests still require validation.' -ForegroundColor Green
