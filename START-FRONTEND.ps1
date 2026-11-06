$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$agyPath = Join-Path $env:LOCALAPPDATA 'agy/bin/agy.exe'
if (-not (Test-Path -LiteralPath $agyPath)) { throw 'Antigravity CLI not found.' }
$taskPrompt = Get-Content -LiteralPath (Join-Path $PSScriptRoot '.agent-sync/tasks/UI-01.md') -Raw -Encoding UTF8
Write-Host 'Task UI-01 | Gemini 3.8 Flash (High) | frontend only'
Write-Host 'Review any permission requests in this window. No push or deployment is authorized.'
& $agyPath --model 'gemini-3.8-flash-high' --mode accept-edits --print $taskPrompt --print-timeout 20m
$taskExitCode = $LASTEXITCODE
Write-Host "Antigravity exit code: $taskExitCode. Codex review is still required."
Read-Host 'Press Enter to close'
