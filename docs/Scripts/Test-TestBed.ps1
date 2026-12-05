function Test-TestBed {
    param (
        [ValidateSet("Docker", "Native")]
        [string]$Mode = "Docker"
    )

    if ($Mode -eq "Docker") {
        $MvcUrl = "http://localhost:7100"
        $ApiUrl = "http://localhost:7101"
    }
    else {
        $MvcUrl = "https://localhost:7103"
        $ApiUrl = "https://localhost:7102"
    }

    $Endpoints = @(
        @{ Name = "MVC Homepage"; Url = "$MvcUrl/"; Expected = "" }
        @{ Name = "MVC Health"; Url = "$MvcUrl/Health"; Expected = "API is connected and ready." }
        @{ Name = "API Liveness"; Url = "$ApiUrl/health/live"; Expected = "Healthy" }
        @{ Name = "API Database Readiness"; Url = "$ApiUrl/health/ready"; Expected = "Healthy" }
        @{ Name = "Swagger"; Url = "$ApiUrl/swagger/v1/swagger.json"; Expected = "openapi" }
    )

    $Passed = 0

    Write-Host "`nSwiftSeat Smoke Tests - $Mode" -ForegroundColor Cyan

    foreach ($Endpoint in $Endpoints) {
        try {
            $Response = Invoke-WebRequest `
                -Uri $Endpoint.Url `
                -UseBasicParsing `
                -TimeoutSec 15 `
                -ErrorAction Stop

            $ContentValid = (
                -not $Endpoint.Expected -or
                $Response.Content.Contains($Endpoint.Expected)
            )

            if ($Response.StatusCode -eq 200 -and $ContentValid) {
                Write-Host "[PASS] $($Endpoint.Name)" -ForegroundColor Green
                $Passed++
            }
            else {
                Write-Host "[FAIL] $($Endpoint.Name)" -ForegroundColor Red
            }
        }
        catch {
            Write-Host "[FAIL] $($Endpoint.Name)" -ForegroundColor Red
            Write-Host $_.Exception.Message
        }
    }

    Write-Host "`nPassed: $Passed/$($Endpoints.Count)"

    return ($Passed -eq $Endpoints.Count)
}