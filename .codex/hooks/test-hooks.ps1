$ErrorActionPreference = 'Stop'

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw $Message }
}

function Invoke-Hook {
    param([string]$ScriptPath, [string]$WorkingDirectory, [hashtable]$Payload)
    $startInfo = New-Object Diagnostics.ProcessStartInfo
    $startInfo.FileName = 'powershell.exe'
    $startInfo.Arguments = '-NoProfile -ExecutionPolicy Bypass -File "' + $ScriptPath + '"'
    $startInfo.WorkingDirectory = $WorkingDirectory
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.RedirectStandardInput = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $process = [Diagnostics.Process]::Start($startInfo)
    $process.StandardInput.WriteLine(($Payload | ConvertTo-Json -Compress -Depth 6))
    $process.StandardInput.Close()
    $stdout = $process.StandardOutput.ReadToEnd()
    $stderr = $process.StandardError.ReadToEnd()
    $process.WaitForExit()
    $result = [pscustomobject]@{ ExitCode = $process.ExitCode; Stdout = $stdout.Trim(); Stderr = $stderr.Trim() }
    $process.Dispose()
    return $result
}

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$prePath = Join-Path $PSScriptRoot 'pre-tool-git-guard.ps1'
$postPath = Join-Path $PSScriptRoot 'post-edit-diff-check.ps1'
$preAllowed = @('git status --short', 'git diff --check', "Write-Output 'git reset --hard HEAD'")
$preBlocked = @('git reset --hard HEAD', 'Set-Location C:\Temp; git reset --hard HEAD', 'Write-Output ok; git reset --hard HEAD', 'git -C C:\Temp reset --hard HEAD', 'git.exe reset --hard HEAD', 'git clean -fd', 'git push origin main --force')

foreach ($command in $preAllowed) {
    $result = Invoke-Hook $prePath $root @{ hook_event_name = 'PreToolUse'; tool_name = 'Bash'; tool_input = @{ command = $command } }
    Assert-True ($result.ExitCode -eq 0 -and [string]::IsNullOrWhiteSpace($result.Stdout)) "PreToolUse allowed case failed: $command"
}
foreach ($command in $preBlocked) {
    $result = Invoke-Hook $prePath $root @{ hook_event_name = 'PreToolUse'; tool_name = 'Bash'; tool_input = @{ command = $command } }
    Assert-True ($result.ExitCode -eq 0) "PreToolUse blocked case exit failed: $command"
    $json = $result.Stdout | ConvertFrom-Json
    Assert-True ($json.hookSpecificOutput.hookEventName -eq 'PreToolUse' -and $json.hookSpecificOutput.permissionDecision -eq 'deny') "PreToolUse did not deny: $command"
}

$tempRoot = Join-Path $env:TEMP ('TradingPractice-HookSynthetic-' + [guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $tempRoot | Out-Null
try {
    git -C $tempRoot init | Out-Null
    Set-Content -LiteralPath (Join-Path $tempRoot 'tracked.txt') -Value 'clean' -Encoding ASCII
    git -C $tempRoot add -- tracked.txt | Out-Null
    git -C $tempRoot -c user.name=HookTest -c user.email=hook@test.invalid -c commit.gpgsign=false commit -m baseline | Out-Null
    $postClean = Invoke-Hook $postPath $tempRoot @{ hook_event_name = 'PostToolUse'; tool_name = 'apply_patch'; tool_input = @{ command = 'test' } }
    Assert-True ($postClean.ExitCode -eq 0 -and [string]::IsNullOrWhiteSpace($postClean.Stdout)) 'PostToolUse clean path failed.'
    Add-Content -LiteralPath (Join-Path $tempRoot 'tracked.txt') -Value '<<<<<<< HOOK_TEST' -Encoding ASCII
    Add-Content -LiteralPath (Join-Path $tempRoot 'tracked.txt') -Value '=======' -Encoding ASCII
    Add-Content -LiteralPath (Join-Path $tempRoot 'tracked.txt') -Value '>>>>>>> HOOK_TEST' -Encoding ASCII
    $postFailure = Invoke-Hook $postPath $tempRoot @{ hook_event_name = 'PostToolUse'; tool_name = 'apply_patch'; tool_input = @{ command = 'test' } }
    Assert-True ($postFailure.ExitCode -eq 0) 'PostToolUse failure path returned unexpected exit code.'
    $postJson = $postFailure.Stdout | ConvertFrom-Json
    Assert-True ($postJson.decision -eq 'block' -and $postJson.hookSpecificOutput.hookEventName -eq 'PostToolUse') 'PostToolUse decision JSON invalid.'
    Assert-True ($postJson.hookSpecificOutput.additionalContext -and -not $postJson.hookSpecificOutput.systemMessage) 'PostToolUse output fields invalid.'
    Write-Output 'HOOK SYNTHETIC TEST PASS'
} finally {
    if (Test-Path -LiteralPath $tempRoot) { Remove-Item -LiteralPath $tempRoot -Recurse -Force }
}
