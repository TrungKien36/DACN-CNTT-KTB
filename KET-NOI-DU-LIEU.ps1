$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
try {
    $dockerCommand = Get-Command docker -ErrorAction SilentlyContinue
    $dockerPath = if ($dockerCommand) { $dockerCommand.Source } else { $null }
    if (-not $dockerPath) {
        foreach ($candidate in @('C:\Program Files\Docker\Docker\resources\bin\docker.exe', (Join-Path $env:LOCALAPPDATA 'Programs/DockerDesktop/resources/bin/docker.exe'))) {
            if (Test-Path -LiteralPath $candidate) { $dockerPath = $candidate; break }
        }
    }
    if (-not $dockerPath) { throw 'Docker Desktop is not installed. Install it, open it, then run this file again.' }
    $contextHost = & $dockerPath context inspect --format '{{.Endpoints.docker.Host}}'
    if ($LASTEXITCODE -ne 0 -or $contextHost -notmatch '^(npipe|unix)://') { throw 'Select a local Docker Desktop context first. This setup does not modify remote Docker hosts.' }
    & $dockerPath info --format '{{.OSType}}'
    if ($LASTEXITCODE -ne 0) { throw 'Docker engine is not running. Open Docker Desktop and wait until it is ready.' }

    $envPath = Join-Path $PSScriptRoot '.env'
    if (-not (Test-Path -LiteralPath $envPath)) {
        function New-LocalSecret {
            $bytes = New-Object byte[] 32
            $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
            try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
            return ([BitConverter]::ToString($bytes)).Replace('-', '').ToLowerInvariant()
        }
        $envLines = @(
            ('POSTGRES_PASSWORD=' + (New-LocalSecret)),
            ('JWT_SECRET=' + (New-LocalSecret)),
            ('AI_SERVICE_KEY=' + (New-LocalSecret)),
            'LLM_API_KEY=', 'LLM_MODEL=gpt-4o-mini',
            'LLM_BASE_URL=https://api.openai.com/v1', 'OPENAI_API_KEY='
        )
        [IO.File]::WriteAllLines($envPath, $envLines, [Text.UTF8Encoding]::new($false))
        Write-Host 'Created local configuration. Secrets are not printed and are ignored by Git.'
    } else {
        Write-Host 'Keeping the existing .env unchanged.'
    }

    Write-Host '[1/4] Starting PostgreSQL, Redis, backend and AI service...'
    & $dockerPath compose up -d --build
    if ($LASTEXITCODE -ne 0) { throw 'Container startup failed. Keep this window open and share the error message.' }
    Write-Host '[2/4] Creating missing database tables (no forced data deletion)...'
    & $dockerPath compose exec -T backend npm run db:push
    if ($LASTEXITCODE -ne 0) { throw 'Database schema setup stopped. No --accept-data-loss option is used.' }
    Write-Host '[3/4] Adding sample courses, lessons and placement questions...'
    & $dockerPath compose exec -T backend npm run db:seed
    if ($LASTEXITCODE -ne 0) { throw 'Sample data setup failed.' }
    Write-Host '[4/4] Checking API and database connectivity...'
    $healthy = $false
    for ($attempt = 0; $attempt -lt 12; $attempt++) {
        try {
            $health = Invoke-RestMethod -Uri 'http://localhost:4000/api/health' -TimeoutSec 5
            if ($health.status -eq 'ok') { $healthy = $true; break }
        } catch { Start-Sleep -Seconds 2 }
    }
    if (-not $healthy) { throw 'API health check failed. Check Docker Desktop logs for the backend container.' }
    Write-Host 'PASS: PostgreSQL connected and API health is OK.' -ForegroundColor Green
    Write-Host 'PostgreSQL: localhost:5432 | database: ktb | user: ktb'
    Write-Host 'Redis: localhost:6379 | API: http://localhost:4000/api'
    Write-Host 'No default admin password was created. Text-only AI demo works without paid API keys.'
    Write-Host 'Next: start the frontend on localhost:3000, select Live API, and register a student account.'
} catch {
    Write-Host ('STOP: ' + $_.Exception.Message) -ForegroundColor Red
} finally {
    Read-Host 'Press Enter to close'
}
