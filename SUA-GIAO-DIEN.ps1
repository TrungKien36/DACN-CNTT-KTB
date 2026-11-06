$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$agyPath = Join-Path $env:LOCALAPPDATA 'agy/bin/agy.exe'
if (-not (Test-Path -LiteralPath $agyPath)) { throw 'Antigravity CLI not found.' }
$findings = Get-Content -LiteralPath (Join-Path $PSScriptRoot '.agent-sync/tasks/UI-01-REVIEW-2.md') -Raw -Encoding UTF8
$prompt = @'
[REFACTOR_PROMPT] UI-01, review loop 2. Continue the same conversation and use Gemini 3.8 Flash (High).
Codex rejected the first handoff due to confirmed API contract failures and clipped mobile UI. Fix all findings below. No confirmation needed for the approved direction; request individual tool permissions interactively if needed. If the old npm start task is running, stop only that project's server before rebuilding and restart after the build.
Read Scope: client/, .agent-sync/API-CONTRACT.md, .agent-sync/tasks/UI-01-REVIEW-2.md, .agent-sync/artifacts/UI-01/, .antigravity/skills/ui-gamification/SKILL.md. To verify real shapes you may READ backend-core/src/server.js, backend-core/src/domain.js and ai-service/main.py only. Never read .env or credentials.
Write Scope: client/, .agent-sync/artifacts/UI-01/ only.
Forbidden: editing backend-core/, ai-service/, .git/, global TODO/CHANGELOG, API contract, launchers, global settings or any external directories. Do not commit, push, deploy, install system software, change permissions or launch parallel agents. Do not close the task.
Report exact fixes, commands and results, known limitations, and updated browser evidence. No false claims from build success alone. Update Walkthrough.md truthfully. Stop and report external blockers rather than inventing backend behavior.
'@
Write-Host 'UI-01 | Review loop 2 | Gemini 3.8 Flash (High)'
& $agyPath --conversation '72d8554a-a7c8-4e05-b75c-c95432edae49' --model 'gemini-3.8-flash-high' --mode accept-edits --prompt-interactive ($prompt + "`n`n" + $findings)
Write-Host 'Review loop ended. Codex must verify the files before completion.'
Read-Host 'Press Enter to close'
