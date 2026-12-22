$ErrorActionPreference = 'Stop'
function New-DenyOutput { param([string]$Reason); @{ hookSpecificOutput = @{ hookEventName = 'PreToolUse'; permissionDecision = 'deny'; permissionDecisionReason = $Reason } } | ConvertTo-Json -Compress }
$inputText = [Console]::In.ReadToEnd()
if ([string]::IsNullOrWhiteSpace($inputText)) { exit 0 }
try { $payload = $inputText | ConvertFrom-Json; $hookEventName = [string]$payload.hook_event_name; $toolName = [string]$payload.tool_name; $command = [string]$payload.tool_input.command } catch { exit 0 }
if ($hookEventName -and $hookEventName -ne 'PreToolUse') { exit 0 }
if ($toolName -and $toolName -ne 'Bash') { exit 0 }
if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }
$tokens = $null; $parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseInput($command, [ref]$tokens, [ref]$parseErrors)
$danger = $null
if ($parseErrors.Count -gt 0) {
    $fallback = @(
        @{ Pattern = '(?i)\bgit(?:\.exe)?\b[^\r\n]*\breset\s+--hard\b'; Reason = 'blocked destructive git reset --hard command' },
        @{ Pattern = '(?i)\bgit(?:\.exe)?\b[^\r\n]*\bclean\b[^\r\n]*-\S*f\S*'; Reason = 'blocked forced git clean command' },
        @{ Pattern = '(?i)\bgit(?:\.exe)?\b[^\r\n]*\bpush\b[^\r\n]*(--force|-f)\b'; Reason = 'blocked forced git push command' },
        @{ Pattern = '(?i)\bRemove-Item\b(?=[\s\S]*-Recurse)(?=[\s\S]*-Force)'; Reason = 'blocked recursive forced Remove-Item command' },
        @{ Pattern = '(?i)\b(rd|rmdir)\s+/s\b'; Reason = 'blocked recursive directory removal command' },
        @{ Pattern = '(?i)\brm\s+-rf\b'; Reason = 'blocked recursive forced removal command' })
    foreach ($item in $fallback) { if ($command -match $item.Pattern) { $danger = $item.Reason; break } }
} else {
    $commandAsts = @($ast.FindAll({ param($node) $node -is [System.Management.Automation.Language.CommandAst] }, $true))
    foreach ($commandAst in $commandAsts) {
        $name = [string]$commandAst.GetCommandName()
        if ([string]::IsNullOrWhiteSpace($name)) { continue }
        $name = [System.IO.Path]::GetFileName($name).ToLowerInvariant()
        $argumentText = (($commandAst.CommandElements | Select-Object -Skip 1 | ForEach-Object { $_.Extent.Text }) -join ' ').ToLowerInvariant()
        if ($name -eq 'git' -or $name -eq 'git.exe') {
            if ($argumentText -match '(?<!\S)reset(?=\s|$)' -and $argumentText -match '(?<!\S)--hard(?=\s|$)') { $danger = 'blocked destructive git reset --hard command' }
            elseif ($argumentText -match '(?<!\S)clean(?=\s|$)' -and $argumentText -match '(?<!\S)-\S*f\S*(?=\s|$)') { $danger = 'blocked forced git clean command' }
            elseif ($argumentText -match '(?<!\S)checkout(?=\s|$)' -and $argumentText -match '(?<!\S)--(?=\s|$)') { $danger = 'blocked git checkout -- command' }
            elseif ($argumentText -match '(?<!\S)restore(?=\s|$)') { $danger = 'blocked git restore command' }
            elseif ($argumentText -match '(?<!\S)rebase(?=\s|$)') { $danger = 'blocked git rebase command' }
            elseif ($argumentText -match '(?<!\S)commit(?=\s|$)' -and $argumentText -match '(?<!\S)--amend(?=\s|$)') { $danger = 'blocked git commit --amend command' }
            elseif ($argumentText -match '(?<!\S)branch(?=\s|$)' -and $argumentText -match '(?<!\S)-d(?=\s|$)') { $danger = 'blocked forced branch deletion command' }
            elseif ($argumentText -match '(?<!\S)push(?=\s|$)' -and $argumentText -match '(?<!\S)(--force|-f)(?=\s|$)') { $danger = 'blocked forced git push command' }
        } elseif ($name -eq 'rm' -and $argumentText -match '(?<!\S)-rf(?=\s|$)') { $danger = 'blocked recursive forced removal command' }
        elseif ($name -eq 'remove-item' -and $argumentText -match '(?<!\S)-recurse(?=\s|$)' -and $argumentText -match '(?<!\S)-force(?=\s|$)') { $danger = 'blocked recursive forced Remove-Item command' }
        elseif (($name -eq 'rd' -or $name -eq 'rmdir') -and $argumentText -match '(?i)(?<!\S)/s(?=\s|$)') { $danger = 'blocked recursive directory removal command' }
        if ($null -ne $danger) { break }
    }
}
if ($null -ne $danger) { New-DenyOutput -Reason $danger }
exit 0
