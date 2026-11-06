$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$agyPath = Join-Path $env:LOCALAPPDATA 'agy/bin/agy.exe'
if (-not (Test-Path -LiteralPath $agyPath)) { throw 'Antigravity CLI not found.' }
$taskPrompt = Get-Content -LiteralPath (Join-Path $PSScriptRoot '.agent-sync/tasks/UI-01.md') -Raw -Encoding UTF8
Write-Host 'Task UI-01 | Gemini 3.8 Flash (High) | frontend only'
Write-Host 'Review any permission requests in this window. No push or deployment is authorized.'
Write-Host 'Interactive mode: keep this window open and respond to permission prompts.'
$followup = "Continue UI-01 in this same conversation. The previous headless run was blocked on command permission and produced no frontend files. Proceed with the approved task within Write Scope; request individual command permissions interactively when needed. Do not broaden scope, push, deploy or change global permissions.`n`n" + $taskPrompt
& $agyPath --conversation '72d8554a-a7c8-4e05-b75c-c95432edae49' --model 'gemini-3.8-flash-high' --mode accept-edits --prompt-interactive $followup
$taskExitCode = $LASTEXITCODE
Write-Host "Antigravity exit code: $taskExitCode. This is not proof of task completion. Codex review is still required."
Read-Host 'Press Enter to close'
