[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

function Invoke-Checked {
    param([string]$Executable, [string[]]$ArgumentList)

    & $Executable @ArgumentList
    if ($LASTEXITCODE -ne 0) {
        throw "$([IO.Path]::GetFileName($Executable)) $($ArgumentList[0]) failed with exit code $LASTEXITCODE."
    }
}

function Get-LoopbackPort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    try {
        $listener.Start()
        return $listener.LocalEndpoint.Port
    }
    finally {
        $listener.Stop()
    }
}

$runName = 'finance-tracker-check-' + [Guid]::NewGuid().ToString('N').Substring(0, 12)
$compose = @('compose', '--project-name', $runName)
$stackStarted = $false
$failed = $false
Push-Location -LiteralPath $PSScriptRoot
Start-Transcript -Path (Join-Path $PSScriptRoot 'verification.log') | Out-Null

try {
    $dotnet = (Get-Command dotnet.exe -ErrorAction SilentlyContinue).Source
    if (!$dotnet) {
        $dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    }

    $docker = (Get-Command docker.exe -ErrorAction SilentlyContinue).Source
    if (!$docker) {
        $docker = @(
            (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\resources\bin\docker.exe')
            (Join-Path $env:ProgramFiles 'Docker\Docker\resources\bin\docker.exe')
        ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }

    if (!$docker) {
        throw 'Docker CLI was not found. Open Docker Desktop and try again.'
    }

    Write-Host 'Checking the .NET SDK and Docker engine'
    Invoke-Checked $dotnet @('--version')
    Invoke-Checked $docker @('version')

    Write-Host 'Restoring, building, and running unit tests'
    Invoke-Checked $dotnet @('restore', 'FinanceTracker.sln')
    Invoke-Checked $dotnet @('build', 'FinanceTracker.sln', '-c', 'Release', '--no-restore')
    Invoke-Checked $dotnet @('test', 'tests/FinanceTracker.Tests', '-c', 'Release', '--no-build')

    $bytes = New-Object byte[] 32
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($bytes)
        $env:JWT_SIGNING_KEY = [Convert]::ToBase64String($bytes)
    }
    finally {
        $random.Dispose()
    }
    $env:POSTGRES_PASSWORD = [Guid]::NewGuid().ToString('N')
    $env:DEMO_ENABLED = 'true'
    $env:DEMO_PASSWORD = [Guid]::NewGuid().ToString('N')
    $env:POSTGRES_PORT = Get-LoopbackPort
    $env:API_PORT = Get-LoopbackPort
    while ($env:API_PORT -eq $env:POSTGRES_PORT) {
        $env:API_PORT = Get-LoopbackPort
    }
    $env:FINANCE_TRACKER_TEST_POSTGRES = "Host=127.0.0.1;Port=$env:POSTGRES_PORT;Database=postgres;Username=finance_tracker;Password=$env:POSTGRES_PASSWORD"

    Write-Host 'Starting disposable PostgreSQL and running integration tests'
    Invoke-Checked $docker ($compose + @('config', '--quiet'))
    $stackStarted = $true
    Invoke-Checked $docker ($compose + @('up', '--wait', '--wait-timeout', '90', 'db'))
    Invoke-Checked $dotnet @('test', 'tests/FinanceTracker.IntegrationTests', '-c', 'Release', '--no-build')

    Write-Host 'Building and checking the Docker application'
    Invoke-Checked $docker ($compose + @('up', '--build', '--detach', 'api'))
    $baseUrl = "http://127.0.0.1:$env:API_PORT"
    $deadline = [DateTime]::UtcNow.AddSeconds(60)
    $ready = $false
    do {
        try {
            $health = Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 3
            $ready = $health.StatusCode -eq 200
        }
        catch {
            Start-Sleep -Seconds 2
        }
    } while (!$ready -and [DateTime]::UtcNow -lt $deadline)

    if (!$ready) {
        throw 'The API readiness endpoint did not return HTTP 200.'
    }

    $homePage = Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/" -TimeoutSec 10
    $openApi = Invoke-RestMethod -Uri "$baseUrl/swagger/v1/swagger.json" -TimeoutSec 10
    if ($homePage.Content -notmatch '<title>Finance Tracker</title>' -or
        !$openApi.paths.PSObject.Properties['/api/transactions']) {
        throw 'The home page or the OpenAPI document did not match the project.'
    }

    $credentials = @{
        email = 'demo@financetracker.example'
        password = $env:DEMO_PASSWORD
    } | ConvertTo-Json -Compress
    $session = Invoke-RestMethod -Method Post -Uri "$baseUrl/api/auth/login" -ContentType 'application/json' -Body $credentials -TimeoutSec 10
    if (!$session.accessToken) {
        throw 'Demo login did not return an access token.'
    }

    $today = [DateTime]::UtcNow
    $from = $today.ToString('yyyy-MM-01')
    $to = $today.ToString('yyyy-MM-dd')
    $headers = @{ Authorization = "Bearer $($session.accessToken)" }
    $report = Invoke-RestMethod -Uri "$baseUrl/api/reports/summary?from=$from&to=$to" -Headers $headers -TimeoutSec 10
    if ($report.income -le 0 -or $report.expense -le 0) {
        throw 'The report did not include the expected seeded income and expenses.'
    }

    Write-Host 'PASS: build, unit and integration tests, migration, readiness, OpenAPI, demo login, and report.'
}
catch {
    $failed = $true
    Write-Host "FAIL: $($_.Exception.Message)" -ForegroundColor Red
    if ($stackStarted) {
        & $docker @compose logs --no-color
    }
}
finally {
    if ($stackStarted) {
        & $docker @compose down --volumes
        if ($LASTEXITCODE -ne 0) {
            $failed = $true
            Write-Host "Cleanup failed for the temporary Compose project $runName."
        }
    }
    Stop-Transcript | Out-Null
    Pop-Location
}

if ($failed) {
    exit 1
}
