[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:8080",
    [string]$ApiKey = "local-development-api-key",
    [string]$Prefix = "ACCEPT-$([DateTimeOffset]::UtcNow.ToString('yyyyMMddHHmmss'))",
    [switch]$VerifyDatabase,
    [string]$DatabaseUser = "airtime",
    [string]$DatabaseName = "airtime_vending"
)

$ErrorActionPreference = "Stop"
$vendUrl = "$($BaseUrl.TrimEnd('/'))/api/v1/vends"

function Assert-Equal {
    param([object]$Actual, [object]$Expected, [string]$Scenario)
    if ($Actual -ne $Expected) {
        throw "$Scenario failed: expected '$Expected', received '$Actual'."
    }
    Write-Host "PASS  $Scenario"
}

function Invoke-Vend {
    param(
        [hashtable]$Payload,
        [switch]$WithoutApiKey
    )

    $headers = @{ "Content-Type" = "application/json" }
    if (-not $WithoutApiKey) {
        $headers["X-API-Key"] = $ApiKey
    }

    try {
        $response = Invoke-WebRequest -Uri $vendUrl -Method Post -Headers $headers -Body ($Payload | ConvertTo-Json -Compress) -ErrorAction Stop
        return [pscustomobject]@{ StatusCode = [int]$response.StatusCode; Content = $response.Content }
    }
    catch {
        if ($null -eq $_.Exception.Response) { throw }
        return [pscustomobject]@{ StatusCode = [int]$_.Exception.Response.StatusCode; Content = $null }
    }
}

function New-VendPayload {
    param([string]$Reference, [string]$Msisdn = "08031234567", [long]$AmountMinor = 100000)
    return @{ clientReference = $Reference; msisdn = $Msisdn; network = "MTN"; amountMinor = $AmountMinor }
}

Write-Host "Running non-destructive acceptance checks with reference prefix '$Prefix'."

Assert-Equal (Invoke-WebRequest -UseBasicParsing "$BaseUrl/health/live").StatusCode 200 "liveness endpoint"
Assert-Equal (Invoke-WebRequest -UseBasicParsing "$BaseUrl/health/ready").StatusCode 200 "readiness endpoint"

$unauthorized = Invoke-Vend (New-VendPayload "$Prefix-NO-KEY") -WithoutApiKey
Assert-Equal $unauthorized.StatusCode 401 "API key enforcement"

$invalid = Invoke-Vend (New-VendPayload "$Prefix-INVALID" -AmountMinor 0)
Assert-Equal $invalid.StatusCode 400 "request validation"

$successReference = "$Prefix-SUCCESS"
$success = Invoke-Vend (New-VendPayload $successReference)
Assert-Equal $success.StatusCode 201 "successful vend"

$replay = Invoke-Vend (New-VendPayload $successReference)
Assert-Equal $replay.StatusCode 200 "idempotent replay"

$conflict = Invoke-Vend (New-VendPayload $successReference -AmountMinor 200000)
Assert-Equal $conflict.StatusCode 409 "idempotency conflict"

$definiteFailure = Invoke-Vend (New-VendPayload "$Prefix-REJECT" -Msisdn "080312341111")
Assert-Equal $definiteFailure.StatusCode 201 "definite operator rejection"

foreach ($scenario in @(
    @{ Name = "timeout after remote commit"; Suffix = "2222" },
    @{ Name = "malformed operator response"; Suffix = "3333" },
    @{ Name = "operator server failure"; Suffix = "4444" }
)) {
    $result = Invoke-Vend (New-VendPayload "$Prefix-$($scenario.Suffix)" -Msisdn "08031234$($scenario.Suffix)")
    Assert-Equal $result.StatusCode 202 $scenario.Name
}

$parallelReference = "$Prefix-CONCURRENT"
$parallelPayload = New-VendPayload $parallelReference
$parallelJson = $parallelPayload | ConvertTo-Json -Compress
$httpClient = [System.Net.Http.HttpClient]::new()
$httpClient.DefaultRequestHeaders.Add("X-API-Key", $ApiKey)
try {
    $tasks = 1..10 | ForEach-Object {
        $content = [System.Net.Http.StringContent]::new($parallelJson, [System.Text.Encoding]::UTF8, "application/json")
        $httpClient.PostAsync($vendUrl, $content)
    }
    [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$tasks)
    $statusCodes = $tasks | ForEach-Object { [int]$_.Result.StatusCode }
    Assert-Equal ($statusCodes | Where-Object { $_ -eq 201 }).Count 1 "concurrent idempotency owner election"
    if (($statusCodes | Where-Object { $_ -notin 200, 201, 202 }).Count -ne 0) {
        throw "concurrent idempotency replay returned an unexpected HTTP status: $($statusCodes -join ', ')."
    }
    Write-Host "PASS  concurrent idempotency replay"
}
finally {
    $httpClient.Dispose()
}

if ($VerifyDatabase) {
    $escapedReference = $parallelReference.Replace("'", "''")
    $vendCount = & docker compose exec -T postgres psql -U $DatabaseUser -d $DatabaseName -tAc "SELECT COUNT(*) FROM vends WHERE client_reference = '$escapedReference';"
    Assert-Equal $vendCount.Trim() "1" "one durable vend for concurrent requests"

    $unbalanced = & docker compose exec -T postgres psql -U $DatabaseUser -d $DatabaseName -tAc "SELECT COUNT(*) FROM (SELECT e.journal_id FROM ledger_entries e JOIN ledger_journals j ON j.id = e.journal_id JOIN vends v ON v.id = j.vend_id WHERE v.client_reference LIKE '$Prefix%' GROUP BY e.journal_id HAVING SUM(CASE WHEN e.side = 'Debit' THEN e.amount_minor ELSE 0 END) <> SUM(CASE WHEN e.side = 'Credit' THEN e.amount_minor ELSE 0 END)) AS invalid_journals;"
    Assert-Equal $unbalanced.Trim() "0" "balanced persisted journals"
}

Write-Host "Acceptance checks completed. Test data remains in the development database for inspection."
