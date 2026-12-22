$ErrorActionPreference = 'SilentlyContinue'
try {
    $repoRoot = (& git rev-parse --show-toplevel 2>$null)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($repoRoot)) { exit 0 }
    $repoRoot = $repoRoot.Trim()
    $output = @(& git -C $repoRoot diff --check 2>&1)
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        $details = (($output | ForEach-Object { [string]$_ }) -join "`n").Trim()
        if ([string]::IsNullOrWhiteSpace($details)) { $details = 'git diff --check returned a non-zero exit code.' }
        @{
            decision = 'block'
            reason = "git diff --check failed: $details"
            hookSpecificOutput = @{
                hookEventName = 'PostToolUse'
                additionalContext = '請先修正目前 diff 錯誤並清理暫時修改，再繼續。'
            }
        } | ConvertTo-Json -Compress -Depth 4
    }
} catch {
    exit 0
}
exit 0
