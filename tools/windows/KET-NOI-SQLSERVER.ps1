param([string]$Server)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
try {
    if ([string]::IsNullOrWhiteSpace($Server)) {
        $Server = Read-Host 'Enter the SQL Server name or instance to inspect'
    }
    if ([string]::IsNullOrWhiteSpace($Server)) { throw 'A server name is required.' }
    $sqlCommand = Get-Command sqlcmd -ErrorAction SilentlyContinue
    if (-not $sqlCommand) { throw 'Install Microsoft sqlcmd tools, or configure the connection manually using SQLSERVER.md.' }
    $sqlcmd = $sqlCommand.Source
    Write-Host ('Checking Windows Authentication: ' + $Server)
    & $sqlcmd -S $Server -E -C -l 10 -b -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS ConnectedServer;'
    if ($LASTEXITCODE -ne 0) { throw 'Cannot connect. Verify the server name and Windows Authentication in SSMS.' }
    $listeners = & $sqlcmd -S $Server -E -C -l 10 -b -h -1 -W -i (Join-Path $projectRoot 'EnglishFun.Web/Data/Scripts/detect-tcp.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect TCP listeners. Configure the connection manually using SQLSERVER.md.' }
    foreach ($line in $listeners) {
        if ($line.Trim() -match '^(\d{1,3}(?:\.\d{1,3}){3}):(\d{1,5})$') {
            $candidateHost = $Matches[1]; $candidatePort = [int]$Matches[2]
            if ($candidatePort -lt 1 -or $candidatePort -gt 65535) { continue }
            $candidate = 'tcp:' + $candidateHost + ',' + $candidatePort
            & $sqlcmd -S $candidate -E -C -l 5 -b -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS VerifiedServer;'
            if ($LASTEXITCODE -eq 0) { Write-Host ('Verified TCP endpoint: ' + $candidate); break }
        }
    }
    Write-Host 'Read SQLSERVER.md. This diagnostic does not write configuration, migrate a database or start the web app.'
} catch {
    Write-Host ('STOP: ' + $_.Exception.Message) -ForegroundColor Red
} finally {
    Read-Host 'Press Enter to close'
}

