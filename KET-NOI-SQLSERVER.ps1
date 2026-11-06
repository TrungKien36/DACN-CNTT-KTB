param([string]$Server = 'DESKTOP-FFS6P5A\SQLEXPRESS01')
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET 10 SDK first.' }
    $sqlCommand = Get-Command sqlcmd -ErrorAction SilentlyContinue
    $sqlcmd = if ($sqlCommand) { $sqlCommand.Source } else { 'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE' }
    if (-not (Test-Path -LiteralPath $sqlcmd)) { throw 'Install Microsoft sqlcmd tools first, or configure the connection manually using SQLSERVER.md.' }
    Write-Host ('[1/3] Checking Windows Authentication: ' + $Server)
    & $sqlcmd -S $Server -E -C -l 10 -b -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS ConnectedServer;'
    if ($LASTEXITCODE -ne 0) { throw 'Cannot connect. Verify the exact server name and Windows Authentication in SSMS.' }
    $listeners = & $sqlcmd -S $Server -E -C -l 10 -b -h -1 -W -i (Join-Path $PSScriptRoot 'sql/detect-tcp.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect TCP listeners. Configure the SQL connection manually using SQLSERVER.md.' }
    $endpoint = $null
    foreach ($line in $listeners) {
        if ($line.Trim() -match '^(\d{1,3}(?:\.\d{1,3}){3}):(\d{1,5})$') {
            $candidateHost = $Matches[1]; $candidatePort = [int]$Matches[2]
            if ($candidatePort -lt 1 -or $candidatePort -gt 65535) { continue }
            $candidate = 'tcp:' + $candidateHost + ',' + $candidatePort
            & $sqlcmd -S $candidate -E -C -l 5 -b -Q 'SET NOCOUNT ON; SELECT @@SERVERNAME AS VerifiedServer;'
            if ($LASTEXITCODE -eq 0) { $endpoint = $candidate; break }
        }
    }
    if (-not $endpoint) { throw 'No reachable TCP listener. Check TCP/IP for this instance in SQL Server Configuration Manager and restart the SQL instance when appropriate. No services or Windows settings were changed.' }
    Write-Host ('[2/3] Configuring MVC database DACN_CNTT_KTB_MVC at ' + $endpoint)
    $configPath = Join-Path $PSScriptRoot 'mvc/EnglishFun.Web/appsettings.Local.json'
    $config = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json } else { [pscustomobject]@{} }
    # Update only database settings; retain any existing AI configuration.
    $config | Add-Member -NotePropertyName Database -NotePropertyValue ([pscustomobject]@{Provider='SqlServer';Demo=$false}) -Force
    $config | Add-Member -NotePropertyName ConnectionStrings -NotePropertyValue ([pscustomobject]@{EnglishFun=('Server=' + $endpoint + ';Database=DACN_CNTT_KTB_MVC;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=10')}) -Force
    [IO.File]::WriteAllText($configPath, ($config | ConvertTo-Json -Depth 20), [Text.UTF8Encoding]::new($false))
    Write-Host '[3/3] Starting ASP.NET Core MVC; EF migrations create the NEW database and tables.'
    Write-Host 'Existing database DACN_CNTT_KTB is not modified. No Node.js or Prisma is used.'
    Write-Host 'Open http://localhost:5080. Register a new student account. Keep this window open.'
    & dotnet run --project mvc/EnglishFun.Web --launch-profile 'SQL Server'
    if ($LASTEXITCODE -ne 0) { throw 'MVC startup failed. Keep the error above. See SQLSERVER.md.' }
} catch {
    Write-Host ('STOP: ' + $_.Exception.Message) -ForegroundColor Red
} finally {
    Read-Host 'Press Enter to close'
}
