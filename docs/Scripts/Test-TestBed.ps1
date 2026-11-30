function Test-TestBed {
    param (
        [hashtable]$Endpoints = @{
            "MVC" = "http://localhost:7100"
            "API" = "http://localhost:7101/weatherforecast"
        }
    )

    $Passed = 0

    foreach ($Name in $Endpoints.Keys) {
        try {
            $Response = Invoke-WebRequest `
                -Uri $Endpoints[$Name] `
                -UseBasicParsing `
                -TimeoutSec 10 `
                -ErrorAction Stop

            if ($Response.StatusCode -eq 200) {
                Write-Host "[PASS] $Name" -ForegroundColor Green
                $Passed++
            }
            else {
                Write-Host "[FAIL] $Name" -ForegroundColor Red
            }
        }
        catch {
            Write-Host "[FAIL] $Name" -ForegroundColor Red
            Write-Host $_.Exception.Message
        }
    }

    Write-Host "`nPassed: $Passed/$($Endpoints.Count)"

    return ($Passed -eq $Endpoints.Count)
}