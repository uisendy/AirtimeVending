$ErrorActionPreference = "Stop"

function Invoke-CheckedCommand {
    param(
        [string]$Name,
        [scriptblock]$Command
    )

    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE."
    }
}

$moneyMatches = Get-ChildItem src/AirtimeVending.Api -Recurse -Filter *.cs | Select-String -Pattern '\b(float|double|decimal)\b'
if ($moneyMatches) {
    $moneyMatches | ForEach-Object { Write-Error $_.ToString() }
    throw "Floating/decimal money types are prohibited in the application source."
}

$lockMatches = Get-ChildItem src/AirtimeVending.Api -Recurse -Filter *.cs | Select-String -Pattern 'SemaphoreSlim|\block\s*\('
if ($lockMatches) {
    $lockMatches | ForEach-Object { Write-Error $_.ToString() }
    throw "Process-local locking must not become the financial idempotency authority."
}

if (Test-Path -LiteralPath ".git") {
    $privateKeyMatches = git grep -n -E -- '-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----' 2>$null
    if ($LASTEXITCODE -eq 0 -and $privateKeyMatches) {
        throw "Private-key material must never be committed."
    }
}
else {
    Write-Warning "Skipping Git-tracked secret scan because this workspace has no .git metadata."
}
$global:LASTEXITCODE = 0

Invoke-CheckedCommand "dotnet tool restore" { dotnet tool restore }
Invoke-CheckedCommand "dotnet restore" { dotnet restore AirtimeVending.slnx }
Invoke-CheckedCommand "dotnet format verification" { dotnet format AirtimeVending.slnx --verify-no-changes --no-restore }
Invoke-CheckedCommand "Release build" { dotnet build AirtimeVending.slnx -c Release --no-restore }
Invoke-CheckedCommand "test suite with coverage" { dotnet test AirtimeVending.slnx -c Release --no-build --settings coverlet.runsettings --collect:"XPlat Code Coverage" }
Invoke-CheckedCommand "dependency vulnerability audit" { dotnet list src/AirtimeVending.Api/AirtimeVending.Api.csproj package --vulnerable --include-transitive }

if (Get-Command docker -ErrorAction SilentlyContinue) {
    Invoke-CheckedCommand "Docker Compose configuration" { docker compose config | Out-Null }
}
