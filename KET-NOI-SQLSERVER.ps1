$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
try {
    $server = 'DESKTOP-FFS6P5A\SQLEXPRESS01'
    $sqlCommand = Get-Command sqlcmd -ErrorAction SilentlyContinue
    $sqlcmd = if ($sqlCommand) { $sqlCommand.Source } else { 'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE' }
    if (-not (Test-Path -LiteralPath $sqlcmd)) { throw 'sqlcmd is not installed. Install Microsoft SQL Server command-line tools first.' }
    Write-Host ('[1/5] Checking Windows Authentication to ' + $server)
    & $sqlcmd -S $server -E -C -l 10 -b -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS ConnectedServer;'
    if ($LASTEXITCODE -ne 0) { throw 'Cannot reach the SQL Server instance. Check that SSMS connects to this exact instance with Windows Authentication. Keep this error message.' }
    Write-Host 'Detecting the actual SQL Server TCP port...'
    $listenerOutput = & $sqlcmd -S $server -E -C -l 10 -b -h -1 -W -i (Join-Path $PSScriptRoot 'backend-core/sqlserver/detect-tcp.sql')
    if ($LASTEXITCODE -ne 0) { throw 'The Windows account cannot read active SQL TCP listeners. Ask the SQL administrator to check the TCP port for SQLEXPRESS01; no server permissions were changed.' }
    $tcpEndpoint = $null
    foreach ($listenerLine in $listenerOutput) {
        $candidate = $listenerLine.Trim()
        if ($candidate -match '^(\d{1,3}(?:\.\d{1,3}){3}):(\d{1,5})$') {
            $candidateHost = $Matches[1]
            $candidatePort = [int]$Matches[2]
            if ($candidatePort -lt 1 -or $candidatePort -gt 65535) { continue }
            & $sqlcmd -S ('tcp:' + $candidateHost + ',' + $candidatePort) -E -C -l 5 -b -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS VerifiedTcpServer;'
            if ($LASTEXITCODE -eq 0) {
                $tcpEndpoint = $candidateHost + ':' + $candidatePort
                break
            }
        }
    }
    if (-not $tcpEndpoint) {
        Write-Host 'No reachable SQL TCP listener was found for this instance.' -ForegroundColor Yellow
        Write-Host 'Open SQL Server Configuration Manager -> SQL Server Network Configuration -> Protocols for SQLEXPRESS01.'
        Write-Host 'Check TCP/IP. If disabled, enable it, then restart SQL Server (SQLEXPRESS01) when other SQL work can be interrupted.'
        throw 'TCP setup is required. No Windows settings, firewall rules or SQL services were changed automatically. See SQLSERVER.md.'
    }
    Write-Host ('Verified TCP endpoint: ' + $tcpEndpoint)
    Write-Host '[2/5] Preparing the project database DACN_CNTT_KTB...'
    & $sqlcmd -S $server -E -C -l 10 -b -i (Join-Path $PSScriptRoot 'backend-core/sqlserver/create-database.sql')
    if ($LASTEXITCODE -ne 0) { throw 'The Windows account could not create/open the project database. No existing database was deleted.' }

    Set-Location -LiteralPath (Join-Path $PSScriptRoot 'backend-core')
    $config = Join-Path (Get-Location) '.env.sqlserver'
    if (-not (Test-Path -LiteralPath $config)) {
        function New-LocalSecret {
            $bytes = New-Object byte[] 32
            $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
            try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
            return ([BitConverter]::ToString($bytes)).Replace('-', '').ToLowerInvariant()
        }
        $values = @(
            'DATABASE_PROVIDER=sqlserver',
            ('DATABASE_URL="sqlserver://' + $tcpEndpoint + ';database=DACN_CNTT_KTB;integratedSecurity=true;trustServerCertificate=true;connectTimeout=10"'),
            ('JWT_SECRET=' + (New-LocalSecret)),
            ('AI_SERVICE_KEY=' + (New-LocalSecret)),
            'CLIENT_ORIGIN=http://localhost:3000',
            'AI_SERVICE_URL=http://localhost:8000', 'PORT=4000'
        )
        [IO.File]::WriteAllLines($config, $values, [Text.UTF8Encoding]::new($false))
    }
    # Repair the previous named-instance URL while preserving every existing secret.
    $connectionLine = 'DATABASE_URL="sqlserver://' + $tcpEndpoint + ';database=DACN_CNTT_KTB;integratedSecurity=true;trustServerCertificate=true;connectTimeout=10"'
    $configLines = @(Get-Content -LiteralPath $config)
    $foundConnection = $false
    $configLines = @($configLines | ForEach-Object {
        if ($_ -match '^DATABASE_URL=') { $foundConnection = $true; $connectionLine } else { $_ }
    })
    if (-not $foundConnection) { $configLines += $connectionLine }
    [IO.File]::WriteAllLines($config, $configLines, [Text.UTF8Encoding]::new($false))
    # Load only this local configuration into this process; do not print secrets.
    foreach ($line in Get-Content -LiteralPath $config) {
        if ($line -match '^([A-Z_]+)=(.*)$') {
            $key = $Matches[1]; $value = $Matches[2].Trim('"')
            [Environment]::SetEnvironmentVariable($key, $value, 'Process')
        }
    }
    Write-Host '[3/5] Installing project connectors if needed...'
    if (-not (Test-Path 'node_modules/@prisma/client/default.js')) {
        & npm.cmd ci
        if ($LASTEXITCODE -ne 0) { throw 'Backend dependency installation failed.' }
    }
    $sqlUrl = $env:DATABASE_URL
    try {
        $env:DATABASE_URL = 'postgresql://unused:unused@localhost:5432/unused'
        & node node_modules/prisma/build/index.js generate
        if ($LASTEXITCODE -ne 0) { throw 'Default client generation failed.' }
    } finally { $env:DATABASE_URL = $sqlUrl }
    & npm.cmd ci --prefix sqlserver --ignore-scripts
    if ($LASTEXITCODE -ne 0) { throw 'SQL Server connector installation failed.' }
    Push-Location sqlserver
    try {
        & node node_modules/prisma/build/index.js generate --schema schema.prisma
        if ($LASTEXITCODE -ne 0) { throw 'SQL Server client generation failed.' }
        Write-Host '[4/5] Creating project tables (no forced data deletion)...'
        & node node_modules/prisma/build/index.js db push --schema schema.prisma --skip-generate
        if ($LASTEXITCODE -ne 0) { throw 'Schema setup stopped. The connector needs TCP/IP access to the SQL instance; see SQLSERVER.md if SSMS works but this step fails.' }
    } finally { Pop-Location }
    & node prisma/seed.js
    if ($LASTEXITCODE -ne 0) { throw 'SQL Server seed failed.' }
    Write-Host '[5/5] Checking database access through the backend...'
    & node --input-type=module -e 'const {db}=await import("./src/db.js"); try {console.log("Courses:", await db.course.count());console.log("Questions:",await db.question.count());}finally{await db.$disconnect();}'
    if ($LASTEXITCODE -ne 0) { throw 'Database verification failed.' }
    Write-Host 'PASS: SQL Server connected. Refresh Databases in SSMS to see DACN_CNTT_KTB.' -ForegroundColor Green
    Write-Host 'Starting backend on http://localhost:4000. Keep this window open; open MO-WEB.cmd in a separate window.'
    & node --env-file=.env.sqlserver src/server.js
} catch {
    Write-Host ('STOP: ' + $_.Exception.Message) -ForegroundColor Red
} finally {
    Read-Host 'Press Enter to close'
}
