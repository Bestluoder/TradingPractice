#requires -Version 5.1
[CmdletBinding()]
param([switch]$CheckSetupBranch)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$runner = Join-Path $PSScriptRoot 'Start-CodexBoundedBatch.ps1'
$prompt = Join-Path $PSScriptRoot '../docs/AUTOMATION_BATCH_PROMPT.md'
$gitExe = (Get-Command git.exe -CommandType Application).Source
$psExe = Join-Path $PSHOME 'powershell.exe'
$tempRoot = (Resolve-Path -LiteralPath $env:TEMP).Path.TrimEnd('\')
$testRoot = Join-Path $tempRoot ('codex-bounded-test-' + [guid]::NewGuid().ToString('N'))
$testReparseDirectory = $null
$stamp = '20260911-120000'
$passed = 0
$previousVerifyLog = $env:CODEX_BATCH_VERIFY_LOG
$previousWorktreeExit = $env:CODEX_BATCH_WORKTREE_EXIT
$previousLocalAppData = $env:LOCALAPPDATA
$previousCliArgsPath = $env:FIXTURE_CLI_ARGS_PATH
$previousInjectionModel = $env:FIXTURE_INJECTION_MODEL
$previousStubPowerShell = $env:FIXTURE_STUB_POWERSHELL
$previousStubScript = $env:FIXTURE_STUB_SCRIPT
$previousStdinPath = $env:FIXTURE_STDIN_PATH
$previousTaskFile = $env:FIXTURE_TASK_FILE

function Assert-Test {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw "FAIL: $Message" }
}
function Pass-Test {
    param([string]$Name)
    $script:passed++
    Write-Host "PASS: $Name"
}
function Git {
    & $gitExe @args | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Fixture git failed: $args" }
}
function Get-FixtureWorktree {
    param([string]$Source)
    return Join-Path $env:LOCALAPPDATA ('OpenAI/Codex/worktrees/' + (Split-Path $Source -Leaf) + '/batch-' + $stamp)
}
function Get-FixtureRecords {
    param([string]$Source)
    return Join-Path $env:LOCALAPPDATA ('OpenAI/Codex/runs/' + (Split-Path $Source -Leaf) + '/batch-' + $stamp)
}
function New-Fixture {
    param([string]$Name, [int]$BaselineExit = 0)
    $path = Join-Path $testRoot $Name
    $null = New-Item -ItemType Directory -Path (Join-Path $path 'tools') -Force
    $null = New-Item -ItemType Directory -Path (Join-Path $path 'docs')
    Copy-Item -LiteralPath $runner -Destination (Join-Path $path 'tools/Start-CodexBoundedBatch.ps1')
    Copy-Item -LiteralPath $prompt -Destination (Join-Path $path 'docs/AUTOMATION_BATCH_PROMPT.md')
    Set-Content -LiteralPath (Join-Path $path 'docs/LEARNING_LOG.md') -Value 'fixture baseline' -Encoding ASCII
    Set-Content -LiteralPath (Join-Path $path '.gitignore') -Value 'packages/' -Encoding ASCII
    $verify = @'
@echo off
echo %CD%>>"%CODEX_BATCH_VERIFY_LOG%"
if exist .git\HEAD exit /b BASELINE_EXIT
exit /b %CODEX_BATCH_WORKTREE_EXIT%
'@
    Set-Content -LiteralPath (Join-Path $path 'verify.cmd') -Value $verify.Replace('BASELINE_EXIT', [string]$BaselineExit) -Encoding ASCII
    Git -C $path init -b master
    Git -C $path config user.name BoundedBatchTest
    Git -C $path config user.email batch-test@example.invalid
    Git -C $path add -- .
    Git -C $path -c user.name=BoundedBatchTest -c user.email=batch-test@example.invalid commit -m fixture
    return $path
}
function Invoke-Prepare {
    param([string]$Source, [string]$Script = $runner, [string]$Scenario = 'None',
        [string]$StorageWorktrees, [string]$StorageRecords,
        [AllowEmptyString()][string]$Model, [AllowEmptyString()][string]$ReasoningEffort,
        [AllowEmptyString()][string]$TaskFile)
    $env:CODEX_BATCH_VERIFY_LOG = Join-Path $testRoot 'verify-calls.log'
    $savedPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $expectedBatchPath = Get-FixtureWorktree $Source
        if ($StorageWorktrees) { $expectedBatchPath = Join-Path $StorageWorktrees ('batch-' + $stamp) }
        $storageArguments = @()
        if ($StorageWorktrees) { $storageArguments += @('-StorageWorktrees', $StorageWorktrees) }
        if ($StorageRecords) { $storageArguments += @('-StorageRecords', $StorageRecords) }
        if ($PSBoundParameters.ContainsKey('Model')) { $storageArguments += @('-Model', $Model) }
        if ($PSBoundParameters.ContainsKey('ReasoningEffort')) { $storageArguments += @('-ReasoningEffort', $ReasoningEffort) }
        if ($PSBoundParameters.ContainsKey('TaskFile')) { $storageArguments += @('-TaskFile', $TaskFile) }
        $env:FIXTURE_CLI_ARGS_PATH = Join-Path $testRoot ('cli-args-' + $Scenario + '.txt')
        $env:FIXTURE_STDIN_PATH = Join-Path $testRoot ('stdin-' + $Scenario + '.txt')
        $env:FIXTURE_TASK_FILE = if ($PSBoundParameters.ContainsKey('TaskFile')) { $TaskFile } else { $null }
        $output = @(& $psExe -NoProfile -NonInteractive -File (Join-Path $testRoot 'invoke.ps1') -Runner $Script -Source $Source -Stamp $stamp -GitExe $gitExe -Audit (Join-Path $testRoot 'commands.log') -Scenario $Scenario -ExpectedBatchPath $expectedBatchPath @storageArguments 2>&1)
        $code = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $savedPreference }
    return [pscustomobject]@{ Code = $code; Output = ($output -join "`n") }
}
function Assert-Rejected {
    param($Result, [string]$Reason)
    Assert-Test ($Result.Code -ne 0 -and $Result.Output.Contains($Reason)) "Expected rejection: $Reason; actual: $($Result.Output)"
}

try {
    Assert-Test (-not (Test-Path -LiteralPath $testRoot)) 'Unique TEMP path'
    $null = New-Item -ItemType Directory -Path $testRoot
    $env:LOCALAPPDATA = Join-Path $testRoot 'local-appdata'
    $env:CODEX_BATCH_WORKTREE_EXIT = '0'
    # These sentinels exist only in the TEMP child process; the production runner has no test bypass.
    $wrapper = @'
param($Runner, $Source, $Stamp, $GitExe, $Audit, $Scenario, $ExpectedBatchPath, $StorageWorktrees, $StorageRecords,
    [AllowEmptyString()][string]$Model, [AllowEmptyString()][string]$ReasoningEffort,
    [AllowEmptyString()][string]$TaskFile)
$scenarioState = @{ Applied = $false }
function Get-Date { param($Format) return $Stamp }
function Get-Command {
    Add-Content -LiteralPath $Audit -Value 'FIXTURE_STUB_RESOLUTION'
    $env:FIXTURE_SCENARIO = $Scenario
    $primary = Join-Path $PSScriptRoot 'codex path with spaces\codex.exe'
    $secondary = Join-Path $PSScriptRoot 'second-codex\codex.exe'
    $missing = Join-Path $PSScriptRoot 'missing-codex\codex.exe'
    if ($Scenario -eq 'ResolveMissing') { return }
    $application = [System.Management.Automation.CommandTypes]::Application
    if ($Scenario -eq 'ResolveTwo') {
        return @(
            [pscustomobject]@{ Source = $primary; Path = $primary; CommandType = $application },
            [pscustomobject]@{ Source = $secondary; Path = $secondary; CommandType = $application }
        )
    }
    if ($Scenario -eq 'ResolveInvalidFirst') {
        return @(
            [pscustomobject]@{ Source = $missing; Path = $missing; CommandType = $application },
            [pscustomobject]@{ Source = $primary; Path = $primary; CommandType = $application }
        )
    }
    return [pscustomobject]@{ Source = $primary; Path = $primary; CommandType = $application }
}
function git {
    Add-Content -LiteralPath $Audit -Value ($args -join ' ')
    $isSourcePath = $false
    if ($args.Count -ge 2) {
        $currentGitPath = [IO.Path]::GetFullPath([string]$args[1]).TrimEnd('\', '/')
        $fixtureSourcePath = [IO.Path]::GetFullPath($Source).TrimEnd('\', '/')
        $isSourcePath = $currentGitPath.Equals($fixtureSourcePath, [StringComparison]::OrdinalIgnoreCase)
    }
    if (@($args | Where-Object { $_ -in @('merge','push','reset','clean','restore','checkout','rebase') }).Count -gt 0) {
        throw 'Forbidden Git operation in launcher'
    }
    $batchPath = $ExpectedBatchPath
    $afterVerify = (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) -and
        (@(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) -contains $batchPath)
    if ($Scenario -eq 'RunTaskBeforeExec' -and -not $scenarioState.Applied -and
        (Test-Path -LiteralPath $batchPath) -and $isSourcePath -and
        $args.Count -ge 4 -and $args[2] -eq 'rev-parse' -and $args[3] -eq 'HEAD') {
        $result = @(& $GitExe @args)
        if ($LASTEXITCODE -ne 0) { throw 'Fixture source HEAD query failed' }
        try {
            Add-Content -LiteralPath $TaskFile -Value 'fixture before-exec mutation' -ErrorAction Stop
            Add-Content -LiteralPath $Audit -Value 'TASK_BEFORE_EXEC_WRITE_SUCCEEDED'
        }
        catch { Add-Content -LiteralPath $Audit -Value ('TASK_BEFORE_EXEC_WRITE_BLOCKED:' + $_.Exception.Message) }
        $scenarioState.Applied = $true
        return $result
    }
    if ($Scenario.StartsWith('RunSource') -and $Scenario -ne 'RunSourceFinally' -and
        $afterVerify -and -not $scenarioState.Applied) {
        $scenarioState.Applied = $true
        if ($Scenario -eq 'RunSourceBranch') { & $GitExe -C $Source switch -c changed-source 2>&1 | Out-Null }
        if ($Scenario -eq 'RunSourceHead') { & $GitExe -C $Source commit --allow-empty -m fixture-source-change 2>&1 | Out-Null }
        if ($Scenario -eq 'RunSourceDirty') { Set-Content -LiteralPath (Join-Path $Source 'source-untracked.txt') -Value changed }
    }
    if ($Scenario -eq 'RunTaskCommitBoundary' -and $args -contains 'commit') {
        try {
            Add-Content -LiteralPath $TaskFile -Value 'fixture commit-boundary mutation' -ErrorAction Stop
            Add-Content -LiteralPath $Audit -Value 'TASK_COMMIT_BOUNDARY_WRITE_SUCCEEDED'
        }
        catch { Add-Content -LiteralPath $Audit -Value ('TASK_COMMIT_BOUNDARY_WRITE_BLOCKED:' + $_.Exception.Message) }
        $replacement = $TaskFile + '.replacement'
        Set-Content -LiteralPath $replacement -Value 'fixture replacement'
        try {
            Move-Item -LiteralPath $replacement -Destination $TaskFile -Force -ErrorAction Stop
            Add-Content -LiteralPath $Audit -Value 'TASK_COMMIT_BOUNDARY_REPLACE_SUCCEEDED'
        }
        catch { Add-Content -LiteralPath $Audit -Value ('TASK_COMMIT_BOUNDARY_REPLACE_BLOCKED:' + $_.Exception.Message) }
        try {
            Remove-Item -LiteralPath $TaskFile -Force -ErrorAction Stop
            Add-Content -LiteralPath $Audit -Value 'TASK_COMMIT_BOUNDARY_DELETE_SUCCEEDED'
        }
        catch { Add-Content -LiteralPath $Audit -Value ('TASK_COMMIT_BOUNDARY_DELETE_BLOCKED:' + $_.Exception.Message) }
    }
    if ($Scenario -eq 'RunTaskHashMismatch' -and -not $scenarioState.Applied -and $isSourcePath -and
        $args.Count -ge 4 -and $args[2] -eq 'rev-parse' -and $args[3] -eq 'HEAD' -and
        (Test-Path -LiteralPath $batchPath) -and (& $GitExe -C $batchPath diff --cached --name-only)) {
        $taskSnapshot.Sha256 = ('0' * 64)
        $scenarioState.Applied = $true
        Add-Content -LiteralPath $Audit -Value 'TASK_EXPECTED_HASH_TAMPERED'
    }
    if ($Scenario -eq 'RunCommitFailure' -and $args -contains 'commit') { throw 'Simulated outer commit failure' }
    if ($Scenario -in @('Branch', 'Head', 'Dirty', 'BatchUnavailable', 'SourceUnavailable') -and $afterVerify) {
        if (-not $scenarioState.Applied) {
            $scenarioState.Applied = $true
            # Fixture-only mutations after worktree verification; never called on the real project.
            if ($Scenario -eq 'Branch') {
                & $GitExe -C $Source switch -c changed-source 2>&1 | Out-Null
                if ($LASTEXITCODE -ne 0) { throw 'Fixture branch mutation failed' }
            }
            if ($Scenario -eq 'Head') {
                & $GitExe -C $Source -c user.name=BoundedBatchTest -c user.email=batch-test@example.invalid commit --allow-empty -m changed-source 2>&1 | Out-Null
                if ($LASTEXITCODE -ne 0) { throw 'Fixture HEAD mutation failed' }
            }
            if ($Scenario -eq 'Dirty') {
                Set-Content -LiteralPath (Join-Path $Source 'source-untracked.txt') -Value changed
            }
            Add-Content -LiteralPath (Join-Path $batchPath 'docs/AUTOMATION_BATCH_PROMPT.md') -Value 'fixture change'
            Set-Content -LiteralPath (Join-Path $batchPath 'batch-untracked.txt') -Value changed
        }
        if ($Scenario -eq 'BatchUnavailable' -and $args[1] -eq $batchPath) { throw 'Simulated batch worktree unavailable' }
        if ($Scenario -eq 'SourceUnavailable' -and $args[1] -eq $Source) { throw 'Simulated source repository unavailable' }
    }
    if ($Scenario -in @('RunSourceFinally', 'RunTaskFinally') -and -not $scenarioState.Applied -and
        $args.Count -ge 3 -and $args[0] -eq '-C' -and $isSourcePath -and $args[2] -eq 'status') {
        $recent = @(Get-Content -LiteralPath $Audit | Select-Object -Last 4)
        $isFinalSourceSnapshot = $recent.Count -eq 4 -and
            $recent[0].EndsWith('rev-parse --show-toplevel') -and
            $recent[1].EndsWith('branch --show-current') -and
            $recent[2].EndsWith('rev-parse HEAD')
        if ($isFinalSourceSnapshot) {
            $result = @(& $GitExe @args)
            if ($LASTEXITCODE -ne 0) { throw 'Fixture final source status failed' }
            if ($Scenario -eq 'RunSourceFinally') {
                Set-Content -LiteralPath (Join-Path $Source 'source-finally-untracked.txt') -Value changed
            }
            else {
                try {
                    Add-Content -LiteralPath $TaskFile -Value 'fixture finally mutation' -ErrorAction Stop
                    Add-Content -LiteralPath $Audit -Value 'TASK_FINALLY_WRITE_SUCCEEDED'
                }
                catch { Add-Content -LiteralPath $Audit -Value ('TASK_FINALLY_WRITE_BLOCKED:' + $_.Exception.Message) }
            }
            $scenarioState.Applied = $true
            return $result
        }
    }
    & $GitExe @args
}
$runnerArguments = @{ RepositoryPath = $Source; PrepareOnly = (-not $Scenario.StartsWith('Run')) }
if ($StorageWorktrees) { $runnerArguments.WorktreeRoot = $StorageWorktrees }
if ($StorageRecords) { $runnerArguments.RunRecordRoot = $StorageRecords }
if ($PSBoundParameters.ContainsKey('Model')) { $runnerArguments.Model = $Model }
if ($PSBoundParameters.ContainsKey('ReasoningEffort')) { $runnerArguments.ReasoningEffort = $ReasoningEffort }
if ($PSBoundParameters.ContainsKey('TaskFile')) { $runnerArguments.TaskFile = $TaskFile }
& $Runner @runnerArguments
exit $LASTEXITCODE
'@
    Set-Content -LiteralPath (Join-Path $testRoot 'invoke.ps1') -Value $wrapper -Encoding UTF8
    $stub = @'
$cliArguments = @()
foreach ($index in 1..13) {
    $value = [Environment]::GetEnvironmentVariable('FIXTURE_ARG_' + $index)
    if ($null -ne $value -and ($value.Length -gt 0 -or $index -le 3)) { $cliArguments += $value }
}
$mode = if ($cliArguments.Count -gt 0) { $cliArguments[0] } else { 'missing' }
Add-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Value ('FIXTURE_STUB_EXEC:' + $mode)
Add-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Value ('FIXTURE_STUB_PATH:' + $env:FIXTURE_SELECTED_EXECUTABLE)
if ($mode -eq 'debug') {
    if (($cliArguments -join '|') -ne 'debug|models|--bundled') { throw "Unexpected model catalog arguments: $cliArguments" }
    $levels = @('low', 'medium', 'high', 'xhigh', 'max', 'ultra') | ForEach-Object { @{ effort = $_ } }
    @{ models = @(
        @{ slug = 'gpt-5.6-sol'; supported_reasoning_levels = $levels },
        @{ slug = 'gpt-6-astra'; supported_reasoning_levels = $levels },
        @{ slug = $env:FIXTURE_INJECTION_MODEL; supported_reasoning_levels = @(@{ effort = 'medium' }) }
    ) } | ConvertTo-Json -Depth 5 -Compress
    exit 0
}
if ($mode -ne 'exec') { throw "Unexpected Codex mode: $mode" }
$cliArguments | ForEach-Object {
    [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_))
} | Set-Content -LiteralPath ($env:FIXTURE_CLI_ARGS_PATH + '.exec') -Encoding ASCII
$outputIndex = [Array]::IndexOf($cliArguments, '--output-last-message')
if ($outputIndex -lt 0 -or $outputIndex + 1 -ge $cliArguments.Count -or
    [Array]::IndexOf($cliArguments, '--sandbox') -lt 0) { throw 'Missing required CLI arguments' }
$resultPath = $cliArguments[$outputIndex + 1]
$scenario = $env:FIXTURE_SCENARIO
$status = 'COMPLETED'
$expected = @('docs/LEARNING_LOG.md')
if ($scenario -in @('RunNoTask', 'RunSourceFinally', 'RunTaskFinally')) { $status = 'NO_ELIGIBLE_TASK'; $expected = @() }
else { Add-Content -LiteralPath 'docs/LEARNING_LOG.md' -Value 'fixture completed evidence' }
if ($scenario -eq 'RunNoTaskDirty') { $status = 'NO_ELIGIBLE_TASK'; $expected = @() }
if ($scenario -eq 'RunExtra') { Set-Content -LiteralPath 'extra.txt' -Value unexpected }
if ($scenario -eq 'RunExpectedMismatch') { $expected = @() }
if ($scenario -eq 'RunFailed') { $status = 'FAILED' }
if ($scenario -eq 'RunProtected') { Add-Content -LiteralPath 'verify.cmd' -Value 'echo forbidden'; $expected += 'verify.cmd' }
$reviewer = 'APPROVED'
if ($scenario -eq 'RunReviewRejected') { $reviewer = 'REJECTED' }
@{ Status = $status; ExpectedFiles = $expected; Summary = 'TEMP fixture only';
   Evidence = @('fixture RED/GREEN; independent fixture review'); Reviewer = $reviewer } |
    ConvertTo-Json | Set-Content -LiteralPath $resultPath -Encoding UTF8
Write-Output 'FIXTURE_STUB_EXECUTED: no actual Codex'
if ($scenario -eq 'RunTaskAfterExec') {
    try {
        Add-Content -LiteralPath $env:FIXTURE_TASK_FILE -Value 'fixture after-exec mutation' -ErrorAction Stop
        Add-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Value 'TASK_AFTER_EXEC_WRITE_SUCCEEDED'
    }
    catch { Add-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Value ('TASK_AFTER_EXEC_WRITE_BLOCKED:' + $_.Exception.Message) }
}
if ($scenario -eq 'RunExitFailure') { exit 7 }
exit 0
'@
    Set-Content -LiteralPath (Join-Path $testRoot 'codex-stub.ps1') -Value $stub -Encoding UTF8
    $forwarder = @'
using System;
using System.Diagnostics;
using System.IO;
using System.Text;

public static class CodexStubForwarder
{
    public static int Main(string[] args)
    {
        Environment.SetEnvironmentVariable("FIXTURE_SELECTED_EXECUTABLE",
            Process.GetCurrentProcess().MainModule.FileName);
        for (int index = 0; index < 13; index++)
        {
            Environment.SetEnvironmentVariable("FIXTURE_ARG_" + (index + 1), index < args.Length ? args[index] : null);
        }
        if (args.Length > 0 && args[0] == "exec")
        {
            string stdin;
            using (var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false, true)))
            {
                stdin = reader.ReadToEnd();
            }
            File.WriteAllText(Environment.GetEnvironmentVariable("FIXTURE_STDIN_PATH"), stdin,
                new UTF8Encoding(false));
        }
        var start = new ProcessStartInfo();
        start.FileName = Environment.GetEnvironmentVariable("FIXTURE_STUB_POWERSHELL");
        start.Arguments = "-NoProfile -NonInteractive -File \"" +
            Environment.GetEnvironmentVariable("FIXTURE_STUB_SCRIPT").Replace("\"", "\\\"") + "\"";
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using (var process = Process.Start(start))
        {
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            Console.Out.Write(output);
            Console.Error.Write(error);
            return process.ExitCode;
        }
    }
}
'@
    $env:FIXTURE_STUB_POWERSHELL = $psExe
    $env:FIXTURE_STUB_SCRIPT = Join-Path $testRoot 'codex-stub.ps1'
    Add-Type -TypeDefinition $forwarder -Language CSharp -OutputAssembly (Join-Path $testRoot 'codex-stub.exe') -OutputType ConsoleApplication
    $primaryCodex = Join-Path $testRoot 'codex path with spaces\codex.exe'
    $secondaryCodex = Join-Path $testRoot 'second-codex\codex.exe'
    $null = New-Item -ItemType Directory -Path (Split-Path $primaryCodex -Parent)
    $null = New-Item -ItemType Directory -Path (Split-Path $secondaryCodex -Parent)
    Copy-Item -LiteralPath (Join-Path $testRoot 'codex-stub.exe') -Destination $primaryCodex
    Copy-Item -LiteralPath (Join-Path $testRoot 'codex-stub.exe') -Destination $secondaryCodex

    $injectionSentinel = Join-Path $testRoot 'argument-injection.txt'
    $env:FIXTURE_INJECTION_MODEL = "fixture-model; Set-Content -LiteralPath '$injectionSentinel' -Value injected; #"

    $taskSource = New-Fixture 'task-file-prepare'
    $taskDirectory = Join-Path $testRoot 'task inputs'
    $null = New-Item -ItemType Directory -Path $taskDirectory
    $taskPath = Join-Path $taskDirectory 'approved task.md'
    $taskText = "Pending 訂單取消規則`r`n`"quoted`"; Set-Content task-injection.txt injected; #`r`nsecond line"
    $taskBytes = (New-Object Text.UTF8Encoding($false)).GetBytes($taskText)
    [IO.File]::WriteAllBytes($taskPath, $taskBytes)
    $taskResult = Invoke-Prepare -Source $taskSource -Scenario 'TaskPrepare' -TaskFile $taskPath
    $taskRecords = Get-FixtureRecords $taskSource
    $taskRecord = Join-Path $taskRecords 'task.md'
    Assert-Test ($taskResult.Code -eq 0 -and (Test-Path -LiteralPath $taskRecord)) "TaskFile PrepareOnly preserves the task record: $($taskResult.Output)"
    $taskSummary = Get-Content -LiteralPath (Join-Path $taskRecords 'summary.json') -Raw | ConvertFrom-Json
    $taskHash = (Get-FileHash -LiteralPath $taskPath -Algorithm SHA256).Hash
    Assert-Test ([Convert]::ToBase64String([IO.File]::ReadAllBytes($taskRecord)) -ceq [Convert]::ToBase64String($taskBytes)) 'Records/task.md preserves exact raw bytes'
    Assert-Test ($taskSummary.TaskFile -ceq $taskPath -and $taskSummary.TaskByteLength -eq $taskBytes.Length -and
        $taskSummary.TaskSha256Before -ceq $taskHash -and $taskSummary.TaskSha256BeforeExec -ceq $taskHash -and
        $taskSummary.TaskSha256After -ceq $taskHash -and $taskSummary.TaskSha256Finally -ceq $taskHash -and
        $taskSummary.TaskRecordSha256 -ceq $taskHash) 'PrepareOnly summary records stable TaskFile hashes and byte length'
    $recordedPrompt = Get-Content -LiteralPath (Join-Path $taskRecords 'prompt.md') -Raw -Encoding UTF8
    $fixedPrompt = Get-Content -LiteralPath $prompt -Raw -Encoding UTF8
    Assert-Test ((($recordedPrompt -replace "`r`n", "`n").Contains(($fixedPrompt -replace "`r`n", "`n"))) -and
        $recordedPrompt.Contains('# User-approved task') -and
        $recordedPrompt.Contains($taskHash) -and $recordedPrompt.Contains([string]$taskBytes.Length) -and
        $recordedPrompt.Contains($taskText)) 'Prompt contains the fixed policy and validated task snapshot with metadata'
    Assert-Test (-not (Test-Path -LiteralPath $env:FIXTURE_STDIN_PATH) -and
        -not (Test-Path -LiteralPath (Join-Path $taskSource 'task-injection.txt'))) 'PrepareOnly does not invoke exec or interpret task shell metacharacters'
    $releasedPrepareStream = [IO.FileStream]::new($taskPath, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    $releasedPrepareStream.Dispose()
    [IO.File]::WriteAllBytes($taskPath, $taskBytes)
    Assert-Test ((Get-FileHash -LiteralPath $taskPath -Algorithm SHA256).Hash -ceq $taskHash) 'PrepareOnly releases its TaskFile handle'
    Pass-Test 'Valid TaskFile PrepareOnly snapshot'

    $invalidTaskRoot = Join-Path $testRoot 'invalid task inputs'
    $null = New-Item -ItemType Directory -Path $invalidTaskRoot
    $blankTask = Join-Path $invalidTaskRoot 'blank.md'
    [IO.File]::WriteAllText($blankTask, " `r`n`t", (New-Object Text.UTF8Encoding($false)))
    $oversizeTask = Join-Path $invalidTaskRoot 'oversize.md'
    [IO.File]::WriteAllBytes($oversizeTask, (New-Object byte[] 65537))
    $invalidUtf8Task = Join-Path $invalidTaskRoot 'invalid-utf8.md'
    [IO.File]::WriteAllBytes($invalidUtf8Task, [byte[]](0xC3, 0x28))
    $reparseTarget = Join-Path $invalidTaskRoot 'reparse-target'
    $null = New-Item -ItemType Directory -Path $reparseTarget
    [IO.File]::WriteAllText((Join-Path $reparseTarget 'task.md'), 'valid through reparse', (New-Object Text.UTF8Encoding($false)))
    $reparseDirectory = Join-Path $invalidTaskRoot 'reparse-directory'
    $testReparseDirectory = $reparseDirectory
    $null = New-Item -ItemType Junction -Path $reparseDirectory -Target $reparseTarget
    $invalidTaskCases = @(
        @{ Name = 'relative'; Path = 'relative-task.md' },
        @{ Name = 'missing'; Path = (Join-Path $invalidTaskRoot 'missing.md') },
        @{ Name = 'directory'; Path = $invalidTaskRoot },
        @{ Name = 'reparse'; Path = (Join-Path $reparseDirectory 'task.md') },
        @{ Name = 'blank'; Path = $blankTask },
        @{ Name = 'oversize'; Path = $oversizeTask },
        @{ Name = 'invalid-utf8'; Path = $invalidUtf8Task },
        @{ Name = 'blank-path'; Path = '   ' }
    )
    foreach ($invalidTask in $invalidTaskCases) {
        $invalidTaskSource = New-Fixture ('invalid-task-' + $invalidTask.Name)
        $invalidTaskHead = & $gitExe -C $invalidTaskSource rev-parse HEAD
        $verifyBefore = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
        $resolutionBefore = if (Test-Path -LiteralPath (Join-Path $testRoot 'commands.log')) {
            @(Get-Content -LiteralPath (Join-Path $testRoot 'commands.log') | Where-Object { $_ -eq 'FIXTURE_STUB_RESOLUTION' }).Count
        } else { 0 }
        $invalidTaskResult = Invoke-Prepare -Source $invalidTaskSource -Scenario ('InvalidTask' + $invalidTask.Name) -TaskFile $invalidTask.Path
        Assert-Rejected $invalidTaskResult 'Invalid TaskFile'
        $verifyAfter = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
        $resolutionAfter = if (Test-Path -LiteralPath (Join-Path $testRoot 'commands.log')) {
            @(Get-Content -LiteralPath (Join-Path $testRoot 'commands.log') | Where-Object { $_ -eq 'FIXTURE_STUB_RESOLUTION' }).Count
        } else { 0 }
        Assert-Test ($verifyAfter -eq $verifyBefore -and $resolutionAfter -eq $resolutionBefore) "$($invalidTask.Name) fails before executable resolution and baseline"
        Assert-Test (-not (Test-Path -LiteralPath (Get-FixtureRecords $invalidTaskSource)) -and
            -not (Test-Path -LiteralPath (Get-FixtureWorktree $invalidTaskSource)) -and
            -not (& $gitExe -C $invalidTaskSource branch --list ('codex/batch-' + $stamp))) "$($invalidTask.Name) creates no Records, branch, or worktree"
        Assert-Test ((& $gitExe -C $invalidTaskSource branch --show-current) -eq 'master' -and
            (& $gitExe -C $invalidTaskSource rev-parse HEAD) -eq $invalidTaskHead -and
            -not (& $gitExe -C $invalidTaskSource status --porcelain)) "$($invalidTask.Name) preserves clean source master"
        Pass-Test "Invalid TaskFile rejected before side effects: $($invalidTask.Name)"
    }
    [IO.Directory]::Delete($reparseDirectory)
    $testReparseDirectory = $null
    Assert-Test (Test-Path -LiteralPath (Join-Path $reparseTarget 'task.md')) 'Removing the test junction preserves its target'

    $lockedTask = Join-Path $invalidTaskRoot 'already-locked.md'
    [IO.File]::WriteAllText($lockedTask, 'locked task', (New-Object Text.UTF8Encoding($false)))
    $lockedSource = New-Fixture 'invalid-task-lock-contention'
    $verifyBefore = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
    $blockingStream = [IO.FileStream]::new($lockedTask, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    try { $lockedResult = Invoke-Prepare -Source $lockedSource -Scenario 'InvalidTaskLockContention' -TaskFile $lockedTask }
    finally { $blockingStream.Dispose() }
    Assert-Rejected $lockedResult 'Invalid TaskFile'
    $verifyAfter = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
    Assert-Test ($verifyAfter -eq $verifyBefore -and
        -not (Test-Path -LiteralPath (Get-FixtureRecords $lockedSource)) -and
        -not (Test-Path -LiteralPath (Get-FixtureWorktree $lockedSource)) -and
        -not (& $gitExe -C $lockedSource branch --list ('codex/batch-' + $stamp))) 'TaskFile lock contention fails before baseline, Records, branch, or worktree'
    Pass-Test 'TaskFile stable read lock contention rejected early'

    $storageSource = New-Fixture 'storage-default'
    $storageResult = Invoke-Prepare $storageSource
    Assert-Test ($storageResult.Code -eq 0) "Default storage preparation: $($storageResult.Output)"
    $defaultWorktree = Join-Path $env:LOCALAPPDATA 'OpenAI/Codex/worktrees/storage-default/batch-20260911-120000'
    $defaultRecords = Join-Path $env:LOCALAPPDATA 'OpenAI/Codex/runs/storage-default/batch-20260911-120000'
    Assert-Test (Test-Path -LiteralPath (Join-Path $defaultRecords 'summary.json')) 'Default records must be in LocalAppData'
    $storageSummary = Get-Content -LiteralPath (Join-Path $defaultRecords 'summary.json') -Raw | ConvertFrom-Json
    Assert-Test ($storageSummary.Worktree -eq $defaultWorktree -and $storageSummary.Records -eq $defaultRecords) 'Default worktree and records match LocalAppData layout'
    Assert-Test (($storageSummary.PSObject.Properties.Name -contains 'Model') -and
        $storageSummary.Model -ceq 'gpt-5.6-sol' -and $storageSummary.ReasoningEffort -ceq 'medium') 'PrepareOnly summary records default model and reasoning effort'
    Assert-Test ($storageSummary.CodexExecutable -ceq $primaryCodex) 'Single Application candidate with spaces is selected and recorded'
    Assert-Test ($null -eq $storageSummary.TaskFile -and $null -eq $storageSummary.TaskByteLength -and
        -not (Test-Path -LiteralPath (Join-Path $defaultRecords 'task.md'))) 'Omitted TaskFile preserves the existing prompt-only behavior'
    $prepareCliAudit = Get-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Raw
    Assert-Test ($prepareCliAudit.Contains('FIXTURE_STUB_EXEC:debug') -and
        -not $prepareCliAudit.Contains('FIXTURE_STUB_EXEC:exec')) 'PrepareOnly queries model support without invoking exec'
    Assert-Test (-not $defaultWorktree.StartsWith($storageSource + '\') -and -not $defaultRecords.StartsWith($storageSource + '\')) 'Both defaults outside source'
    Pass-Test 'LocalAppData default storage'

    $twoSource = New-Fixture 'resolution-two'
    $twoResult = Invoke-Prepare -Source $twoSource -Scenario 'ResolveTwo'
    $twoSummaryPath = Join-Path (Get-FixtureRecords $twoSource) 'summary.json'
    Assert-Test ($twoResult.Code -eq 0 -and (Test-Path -LiteralPath $twoSummaryPath)) "Two-candidate PrepareOnly succeeds and records its summary: $($twoResult.Output)"
    $twoSummary = Get-Content -LiteralPath $twoSummaryPath -Raw | ConvertFrom-Json
    $twoAudit = Get-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Raw
    Assert-Test ($twoSummary.CodexExecutable -ceq $primaryCodex -and
        $twoAudit.Contains('FIXTURE_STUB_EXEC:debug') -and
        -not $twoAudit.Contains('FIXTURE_STUB_EXEC:exec')) 'Two Application candidates select the first and PrepareOnly does not invoke exec'
    Pass-Test 'First valid Application follows command resolution order'

    $invalidFirstSource = New-Fixture 'resolution-invalid-first'
    $invalidFirstResult = Invoke-Prepare -Source $invalidFirstSource -Scenario 'ResolveInvalidFirst'
    Assert-Test ($invalidFirstResult.Code -eq 0) "Invalid-first PrepareOnly safely selects the next candidate: $($invalidFirstResult.Output)"
    $invalidFirstSummary = Get-Content -LiteralPath (Join-Path (Get-FixtureRecords $invalidFirstSource) 'summary.json') -Raw | ConvertFrom-Json
    Assert-Test ($invalidFirstSummary.CodexExecutable -ceq $primaryCodex) 'Invalid first candidate is skipped for the next valid Application'
    Pass-Test 'Invalid first Application candidate handled safely'

    $missingSource = New-Fixture 'resolution-missing'
    $missingHead = & $gitExe -C $missingSource rev-parse HEAD
    $verifyCountBefore = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
    $missingResult = Invoke-Prepare -Source $missingSource -Scenario 'ResolveMissing'
    Assert-Rejected $missingResult 'Cannot find a valid codex.exe Application executable.'
    $verifyCountAfter = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
    Assert-Test ($verifyCountAfter -eq $verifyCountBefore -and
        -not (Test-Path -LiteralPath (Get-FixtureRecords $missingSource)) -and
        -not (Test-Path -LiteralPath (Get-FixtureWorktree $missingSource)) -and
        -not (& $gitExe -C $missingSource branch --list ('codex/batch-' + $stamp))) 'Missing executable fails before baseline, Records, branch, or worktree'
    Assert-Test ((& $gitExe -C $missingSource branch --show-current) -eq 'master' -and
        (& $gitExe -C $missingSource rev-parse HEAD) -eq $missingHead -and
        @(& $gitExe -C $missingSource status --porcelain).Count -eq 0) 'Missing executable preserves clean source master'
    Pass-Test 'Missing Application candidate rejected early'

    $customSource = New-Fixture 'custom-storage'
    $customWorktrees = Join-Path $testRoot 'custom worktrees'
    $customRecords = Join-Path $testRoot 'custom records'
    $customResult = Invoke-Prepare -Source $customSource -StorageWorktrees $customWorktrees -StorageRecords $customRecords
    Assert-Test ($customResult.Code -eq 0) "Custom storage preparation: $($customResult.Output)"
    $customSummary = Get-Content -LiteralPath (Join-Path $customRecords ('batch-' + $stamp + '/summary.json')) -Raw | ConvertFrom-Json
    Assert-Test ($customSummary.Worktree -eq (Join-Path $customWorktrees ('batch-' + $stamp)) -and $customSummary.Records -eq (Join-Path $customRecords ('batch-' + $stamp))) 'Custom roots respected'
    Assert-Test ($customSummary.WorktreeClean -eq $true -and $null -eq $customSummary.CodexExitCode) 'Custom PrepareOnly clean without Codex'
    Pass-Test 'Custom writable storage roots'

    foreach ($invalid in @(
        @{ Name = 'blank-model'; Model = '   '; Reasoning = 'medium'; Reason = 'Model must not be blank.' },
        @{ Name = 'blank-reasoning'; Model = 'gpt-5.6-sol'; Reasoning = '   '; Reason = 'ReasoningEffort must not be blank.' },
        @{ Name = 'unknown-model'; Model = 'not-in-local-catalog'; Reasoning = 'medium'; Reason = 'Model is not supported by the local Codex catalog.' },
        @{ Name = 'invalid-reasoning'; Model = 'gpt-5.6-sol'; Reasoning = 'impossible'; Reason = 'ReasoningEffort is not supported for model.' }
    )) {
        $invalidSource = New-Fixture ('model-' + $invalid.Name)
        $invalidHead = & $gitExe -C $invalidSource rev-parse HEAD
        $verifyCountBefore = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
        $invalidResult = Invoke-Prepare -Source $invalidSource -Model $invalid.Model -ReasoningEffort $invalid.Reasoning
        Assert-Rejected $invalidResult $invalid.Reason
        $verifyCountAfter = if (Test-Path -LiteralPath $env:CODEX_BATCH_VERIFY_LOG) { @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG).Count } else { 0 }
        Assert-Test ($verifyCountAfter -eq $verifyCountBefore) "$($invalid.Name) fails before baseline"
        Assert-Test (-not (& $gitExe -C $invalidSource branch --list ('codex/batch-' + $stamp))) "$($invalid.Name) creates no branch"
        Assert-Test (-not (Test-Path -LiteralPath (Get-FixtureWorktree $invalidSource))) "$($invalid.Name) creates no worktree"
        Assert-Test (-not (Test-Path -LiteralPath (Get-FixtureRecords $invalidSource))) "$($invalid.Name) creates no Records"
        Assert-Test ((& $gitExe -C $invalidSource branch --show-current) -eq 'master' -and
            (& $gitExe -C $invalidSource rev-parse HEAD) -eq $invalidHead -and
            @(& $gitExe -C $invalidSource status --porcelain).Count -eq 0) "$($invalid.Name) preserves clean source master"
        Pass-Test "Invalid model configuration rejected early: $($invalid.Name)"
    }

    foreach ($badCase in @('WorktreeFile', 'RecordFile', 'WorktreeInside', 'RecordInside', 'SameAsSource', 'Relative', 'DriveRoot', 'Overlap')) {
        $badSource = New-Fixture ('bad-storage-' + $badCase)
        $badWorktrees = Join-Path $testRoot ('w-' + $badCase)
        $badRecords = Join-Path $testRoot ('r-' + $badCase)
        if ($badCase -eq 'WorktreeFile') { Set-Content -LiteralPath $badWorktrees -Value 'keep' }
        if ($badCase -eq 'RecordFile') { Set-Content -LiteralPath $badRecords -Value 'keep' }
        if ($badCase -eq 'WorktreeInside') { $badWorktrees = Join-Path $badSource 'inside' }
        if ($badCase -eq 'RecordInside') { $badRecords = Join-Path $badSource 'inside' }
        if ($badCase -eq 'SameAsSource') { $badWorktrees = $badSource }
        if ($badCase -eq 'Relative') { $badRecords = 'relative-records' }
        if ($badCase -eq 'DriveRoot') { $badWorktrees = [IO.Path]::GetPathRoot($testRoot) }
        if ($badCase -eq 'Overlap') { $badRecords = Join-Path $badWorktrees 'nested' }
        $badResult = Invoke-Prepare -Source $badSource -StorageWorktrees $badWorktrees -StorageRecords $badRecords
        $reason = 'Invalid storage root'
        if ($badCase -eq 'Overlap') { $reason = 'Storage roots must not overlap' }
        Assert-Rejected $badResult $reason
        Assert-Test (-not (& $gitExe -C $badSource branch --list ('codex/batch-' + $stamp))) "$badCase creates no branch"
        Assert-Test (@(& $gitExe -C $badSource worktree list --porcelain | Where-Object { $_ -like 'worktree *' }).Count -eq 1) "$badCase creates no worktree"
        Assert-Test (-not (& $gitExe -C $badSource status --porcelain)) "$badCase leaves source clean"
        if ($badCase -ne 'Relative') { Assert-Test (-not (Test-Path -LiteralPath (Join-Path $badRecords ('batch-' + $stamp)))) "$badCase leaves no partial run records" }
        Pass-Test "Invalid storage rejected without batch results: $badCase"
    }

    $text = Get-Content -LiteralPath $runner -Raw
    foreach ($flag in @('--add-dir', '--full-auto', '--sandbox danger-full-access', '--skip-git-repo-check', '--ignore-rules', '--dangerously-bypass-approvals-and-sandbox', '--dangerously-bypass-hook-trust')) {
        Assert-Test (-not $text.Contains($flag)) "Forbidden flag: $flag"
    }
    Pass-Test 'Forbidden parameters absent'

    $notRepo = Join-Path $testRoot 'not-repo'
    $null = New-Item -ItemType Directory -Path $notRepo
    Assert-Rejected (Invoke-Prepare $notRepo) 'Git failed'
    Pass-Test 'Non-Git repository rejected'

    $other = New-Fixture 'other'
    Git -C $other switch -c topic
    Assert-Rejected (Invoke-Prepare $other) 'Source branch must be master'
    Pass-Test 'Non-master rejected'

    $dirty = New-Fixture 'dirty'
    Set-Content -LiteralPath (Join-Path $dirty 'untracked.txt') -Value dirty
    Assert-Rejected (Invoke-Prepare $dirty) 'Source working tree must be clean'
    Pass-Test 'Dirty source rejected'

    $failed = New-Fixture 'baseline-failure' 7
    Assert-Rejected (Invoke-Prepare $failed) 'Baseline verify failed (7)'
    Assert-Test (-not (Test-Path -LiteralPath (Get-FixtureWorktree $failed))) 'Baseline failure created no worktree'
    Pass-Test 'Baseline failure rejected'

    $collision = New-Fixture 'branch-collision'
    Git -C $collision branch ('codex/batch-' + $stamp)
    Assert-Rejected (Invoke-Prepare $collision) 'Batch branch already exists'
    Pass-Test 'Existing branch rejected'

    $pathCollision = New-Fixture 'path-collision'
    $existingPath = Get-FixtureWorktree $pathCollision
    $null = New-Item -ItemType Directory -Path $existingPath -Force
    Set-Content -LiteralPath (Join-Path $existingPath 'keep.txt') -Value keep
    Assert-Rejected (Invoke-Prepare $pathCollision) 'Batch worktree or record path already exists'
    Assert-Test ((Get-Content -LiteralPath (Join-Path $existingPath 'keep.txt')) -eq 'keep') 'Existing path preserved'
    Pass-Test 'Existing directory rejected and preserved'

    $success = New-Fixture 'source with spaces'
    $null = New-Item -ItemType Directory -Path (Join-Path $success 'packages')
    Set-Content -LiteralPath (Join-Path $success 'packages/local.txt') -Value 'local package fixture'
    $before = (& $gitExe -C $success rev-parse HEAD)
    $result = Invoke-Prepare $success (Join-Path $success 'tools/Start-CodexBoundedBatch.ps1')
    Assert-Test ($result.Code -eq 0) "PrepareOnly success: $($result.Output)"
    $worktree = Get-FixtureWorktree $success
    $summary = Get-Content -LiteralPath (Join-Path (Get-FixtureRecords $success) 'summary.json') -Raw | ConvertFrom-Json
    Assert-Test ($summary.BatchBranch -eq ('codex/batch-' + $stamp)) 'Batch branch name'
    Assert-Test ((& $gitExe -C $worktree branch --show-current) -eq $summary.BatchBranch) 'Actual batch branch'
    Assert-Test ($summary.Worktree -eq $worktree -and $worktree.StartsWith($env:LOCALAPPDATA + '\')) 'External LocalAppData worktree'
    Assert-Test (-not $worktree.StartsWith($success + '\', [StringComparison]::OrdinalIgnoreCase)) 'Worktree outside source'
    Assert-Test ($summary.FinalHead -eq $before -and $summary.SourceUnchanged) 'HEAD unchanged'
    Assert-Test ($null -eq $summary.CodexExitCode -and $summary.VerifyExitCode -eq 0) 'No Codex exit; verify success'
    Assert-Test (-not $summary.WorkingTreeStatus) 'Prepared worktree clean'
    Assert-Test ((& $gitExe -C $success branch --show-current) -eq 'master' -and (& $gitExe -C $success rev-parse HEAD) -eq $before) 'Source master preserved'
    Assert-Test (-not (& $gitExe -C $success status --porcelain)) 'Source clean'
    Assert-Test (Test-Path -LiteralPath (Join-Path $worktree 'packages/local.txt')) 'Existing packages copied'
    $verifyCalls = @(Get-Content -LiteralPath $env:CODEX_BATCH_VERIFY_LOG)
    Assert-Test (@($verifyCalls | Where-Object { $_ -eq $success }).Count -eq 1) 'One successful source baseline'
    Assert-Test (@($verifyCalls | Where-Object { $_ -eq $worktree }).Count -eq 1) 'One PrepareOnly worktree verify'
    Write-Host "PrepareOnly evidence: $worktree; $($summary.BatchBranch); HEAD=$before"
    Pass-Test 'PrepareOnly creates clean external worktree without development'

    Assert-Rejected (Invoke-Prepare $success) 'Batch worktree or record path already exists'
    Pass-Test 'Repeated invocation safely rejected'

    $worktreeFail = New-Fixture 'worktree-failure'
    $env:CODEX_BATCH_WORKTREE_EXIT = '9'
    $result = Invoke-Prepare $worktreeFail
    $kept = Get-FixtureWorktree $worktreeFail
    $summary = Get-Content -LiteralPath (Join-Path (Get-FixtureRecords $worktreeFail) 'summary.json') -Raw | ConvertFrom-Json
    Assert-Test ($result.Code -ne 0 -and $summary.VerifyExitCode -eq 9 -and (Test-Path -LiteralPath $kept)) 'Failed verification retains worktree and records'
    Assert-Test ((& $gitExe -C $kept branch --show-current) -eq ('codex/batch-' + $stamp)) 'Failure retains branch'
    Pass-Test 'Worktree verification failure retained'

    $env:CODEX_BATCH_WORKTREE_EXIT = '0'
    foreach ($scenario in @('Branch', 'Head', 'Dirty', 'BatchUnavailable', 'SourceUnavailable')) {
        $changed = New-Fixture ('summary-' + $scenario)
        $originalHead = & $gitExe -C $changed rev-parse HEAD
        $result = Invoke-Prepare -Source $changed -Scenario $scenario
        $batchPath = Get-FixtureWorktree $changed
        $summary = Get-Content -LiteralPath (Join-Path (Get-FixtureRecords $changed) 'summary.json') -Raw | ConvertFrom-Json
        Assert-Test ($result.Code -ne 0) "$scenario must fail safely"
        Assert-Test ($summary.Worktree -eq $batchPath) "$scenario preserves full batch path"
        if ($scenario -eq 'BatchUnavailable') {
            Assert-Test ($summary.FinalHead -eq 'UNKNOWN' -and $summary.WorkingTreeStatus -eq 'UNKNOWN' -and $summary.WorktreeClean -eq 'UNKNOWN' -and $summary.BatchBranch -eq 'UNKNOWN') 'Unavailable batch has explicit UNKNOWN fields'
            Assert-Test ($summary.BatchSummaryError.Contains('Simulated batch worktree unavailable')) 'Unavailable batch has reason'
        }
        else {
            Assert-Test ($summary.FinalHead -eq $originalHead) "$scenario retains batch HEAD independently of source; summary=$($summary | ConvertTo-Json -Compress)"
            $expectedStatus = @(& $gitExe -C $batchPath status --porcelain=v1 --untracked-files=all) -join [Environment]::NewLine
            Assert-Test ($summary.WorkingTreeStatus -eq $expectedStatus -and $expectedStatus.Contains(' M docs/AUTOMATION_BATCH_PROMPT.md') -and $expectedStatus.Contains('?? batch-untracked.txt')) "$scenario preserves exact porcelain and untracked status"
            Assert-Test ($summary.WorktreeClean -eq $false -and $summary.BatchBranch -eq ('codex/batch-' + $stamp)) "$scenario records actual batch branch and dirty state"
        }
        if ($scenario -eq 'SourceUnavailable') {
            Assert-Test ($summary.SourceFinalBranch -eq 'UNKNOWN' -and $summary.SourceFinalHead -eq 'UNKNOWN' -and $summary.SourceFinalStatus -eq 'UNKNOWN') 'Unavailable source has UNKNOWN fields'
            Assert-Test ($summary.SourceSummaryError.Contains('Simulated source repository unavailable')) 'Unavailable source has reason'
        }
        else {
            Assert-Test ($summary.SourceFinalBranch -eq (& $gitExe -C $changed branch --show-current)) "$scenario records actual source final branch"
            Assert-Test ($summary.SourceFinalHead -eq (& $gitExe -C $changed rev-parse HEAD)) "$scenario records actual source final HEAD"
            Assert-Test ($summary.SourceFinalStatus -eq (@(& $gitExe -C $changed status --porcelain=v1 --untracked-files=all) -join [Environment]::NewLine)) "$scenario records actual source final status"
        }
        Assert-Test (Test-Path -LiteralPath (Join-Path $batchPath 'batch-untracked.txt')) "$scenario preserves batch results"
        Pass-Test "Independent final summary: $scenario"
    }

    $boundarySource = New-Fixture 'RunTaskCommitBoundary'
    $boundaryTask = Join-Path $taskDirectory 'RunTaskCommitBoundary.md'
    [IO.File]::WriteAllText($boundaryTask, 'approved completed task', (New-Object Text.UTF8Encoding($false)))
    $boundaryHead = & $gitExe -C $boundarySource rev-parse HEAD
    $boundaryResult = Invoke-Prepare -Source $boundarySource -Scenario 'RunTaskCommitBoundary' -TaskFile $boundaryTask
    $boundaryWorktree = Get-FixtureWorktree $boundarySource
    $boundaryRecords = Get-FixtureRecords $boundarySource
    $boundarySummary = Get-Content -LiteralPath (Join-Path $boundaryRecords 'summary.json') -Raw | ConvertFrom-Json
    $boundaryFinalHead = & $gitExe -C $boundaryWorktree rev-parse HEAD
    $boundaryAudit = Get-Content -LiteralPath (Join-Path $testRoot 'commands.log') -Raw
    $boundaryHash = (Get-FileHash -LiteralPath $boundaryTask -Algorithm SHA256).Hash
    $unsafeCommitThenFailure = $boundaryResult.Code -ne 0 -and $boundarySummary.Result -eq 'FAILED_POLICY' -and
        $boundaryFinalHead -ne $boundaryHead -and $boundaryAudit.Contains('TASK_COMMIT_BOUNDARY_WRITE_SUCCEEDED')
    Assert-Test (-not $unsafeCommitThenFailure) "TaskFile lock must prevent commit-then-FAILED_POLICY; result=$($boundarySummary.Result); start=$boundaryHead; final=$boundaryFinalHead; error=$($boundarySummary.Error)"
    Assert-Test ($boundaryResult.Code -eq 0 -and $boundarySummary.Result -eq 'COMPLETED' -and
        $boundaryFinalHead -ne $boundaryHead -and
        (& $gitExe -C $boundaryWorktree rev-list --count ($boundaryHead + '..HEAD')) -eq '1') 'Completed commit boundary completes with exactly one commit'
    Assert-Test ($boundaryAudit.Contains('TASK_COMMIT_BOUNDARY_WRITE_BLOCKED:') -and
        $boundaryAudit.Contains('TASK_COMMIT_BOUNDARY_REPLACE_BLOCKED:') -and
        $boundaryAudit.Contains('TASK_COMMIT_BOUNDARY_DELETE_BLOCKED:')) 'Completed critical period rejects external write, replacement, and deletion'
    Assert-Test ($boundarySummary.TaskSha256Before -ceq $boundaryHash -and
        $boundarySummary.TaskSha256BeforeExec -ceq $boundaryHash -and
        $boundarySummary.TaskSha256After -ceq $boundaryHash -and
        $boundarySummary.TaskSha256BeforeCommit -ceq $boundaryHash -and
        $boundarySummary.TaskSha256Finally -ceq $boundaryHash -and
        $boundarySummary.TaskRecordSha256 -ceq $boundaryHash) 'Completed critical period retains identical bytes and hashes through finally'
    [IO.File]::WriteAllText($boundaryTask, 'handle released after completed run', (New-Object Text.UTF8Encoding($false)))
    Remove-Item -LiteralPath $boundaryTask -Force
    Assert-Test (-not (Test-Path -LiteralPath $boundaryTask)) 'Completed path releases TaskFile handle after final integrity check'
    Pass-Test 'TaskFile lock spans completed commit boundary'

    foreach ($taskLockScenario in @('RunTaskBeforeExec', 'RunTaskAfterExec', 'RunTaskFinally')) {
        $lockSource = New-Fixture $taskLockScenario
        $lockTask = Join-Path $taskDirectory ($taskLockScenario + '.md')
        [IO.File]::WriteAllText($lockTask, 'approved task snapshot', (New-Object Text.UTF8Encoding($false)))
        $lockHash = (Get-FileHash -LiteralPath $lockTask -Algorithm SHA256).Hash
        $lockHead = & $gitExe -C $lockSource rev-parse HEAD
        $lockResult = Invoke-Prepare -Source $lockSource -Scenario $taskLockScenario -TaskFile $lockTask
        $lockWorktree = Get-FixtureWorktree $lockSource
        $lockRecords = Get-FixtureRecords $lockSource
        $lockSummary = Get-Content -LiteralPath (Join-Path $lockRecords 'summary.json') -Raw | ConvertFrom-Json
        $lockAudit = (Get-Content -LiteralPath (Join-Path $testRoot 'commands.log') -Raw) +
            (Get-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH -Raw)
        $expectedMarker = if ($taskLockScenario -eq 'RunTaskBeforeExec') { 'TASK_BEFORE_EXEC_WRITE_BLOCKED:' }
            elseif ($taskLockScenario -eq 'RunTaskAfterExec') { 'TASK_AFTER_EXEC_WRITE_BLOCKED:' }
            else { 'TASK_FINALLY_WRITE_BLOCKED:' }
        Assert-Test ($lockResult.Code -eq 0 -and $lockAudit.Contains($expectedMarker)) "$taskLockScenario rejects its external write attempt"
        if ($taskLockScenario -eq 'RunTaskFinally') {
            Assert-Test ($lockSummary.Result -eq 'NO_ELIGIBLE_TASK' -and
                (& $gitExe -C $lockWorktree rev-parse HEAD) -eq $lockHead) 'Finally lock remains held through a no-task final check without commit'
        }
        else {
            Assert-Test ($lockSummary.Result -eq 'COMPLETED' -and
                (& $gitExe -C $lockWorktree rev-parse HEAD) -ne $lockHead) "$taskLockScenario completes only after the blocked write"
        }
        Assert-Test ((Get-FileHash -LiteralPath $lockTask -Algorithm SHA256).Hash -ceq $lockHash -and
            $lockSummary.TaskSha256BeforeExec -ceq $lockHash -and $lockSummary.TaskSha256After -ceq $lockHash -and
            $lockSummary.TaskSha256Finally -ceq $lockHash) "$taskLockScenario retains stable TaskFile bytes and hashes"
        [IO.File]::WriteAllText($lockTask, 'released', (New-Object Text.UTF8Encoding($false)))
        Remove-Item -LiteralPath $lockTask -Force
        Assert-Test (-not (Test-Path -LiteralPath $lockTask)) "$taskLockScenario releases the handle after summary"
        Assert-Test ((& $gitExe -C $lockSource branch --show-current) -eq 'master' -and
            (& $gitExe -C $lockSource rev-parse HEAD) -eq $lockHead -and
            -not (& $gitExe -C $lockSource status --porcelain)) "$taskLockScenario preserves source master branch, HEAD, and status"
        Pass-Test "TaskFile lock timing: $taskLockScenario"
    }

    $mismatchSource = New-Fixture 'RunTaskHashMismatch'
    $mismatchTask = Join-Path $taskDirectory 'RunTaskHashMismatch.md'
    [IO.File]::WriteAllText($mismatchTask, 'controlled mismatch task', (New-Object Text.UTF8Encoding($false)))
    $mismatchHead = & $gitExe -C $mismatchSource rev-parse HEAD
    $mismatchResult = Invoke-Prepare -Source $mismatchSource -Scenario 'RunTaskHashMismatch' -TaskFile $mismatchTask
    $mismatchWorktree = Get-FixtureWorktree $mismatchSource
    $mismatchSummary = Get-Content -LiteralPath (Join-Path (Get-FixtureRecords $mismatchSource) 'summary.json') -Raw | ConvertFrom-Json
    Assert-Test ($mismatchResult.Code -ne 0 -and $mismatchSummary.Result -eq 'FAILED_POLICY' -and
        $mismatchSummary.Error.Contains('TaskFile changed at before commit') -and
        (& $gitExe -C $mismatchWorktree rev-parse HEAD) -eq $mismatchHead) 'Controlled pre-commit hash mismatch is FAILED_POLICY without a commit'
    [IO.File]::WriteAllText($mismatchTask, 'released after mismatch', (New-Object Text.UTF8Encoding($false)))
    Remove-Item -LiteralPath $mismatchTask -Force
    Assert-Test (-not (Test-Path -LiteralPath $mismatchTask)) 'Policy failure releases TaskFile handle'
    Pass-Test 'Controlled pre-commit hash mismatch blocks commit'

    foreach ($scenario in @('RunCompleted', 'RunNoTask', 'RunTaskFile', 'RunArgumentIsolation', 'RunNoTaskDirty', 'RunExtra', 'RunExpectedMismatch', 'RunVerifyFailure', 'RunExitFailure', 'RunCommitFailure', 'RunFailed', 'RunProtected', 'RunReviewRejected', 'RunSourceBranch', 'RunSourceHead', 'RunSourceDirty', 'RunSourceFinally')) {
        $fixture = New-Fixture $scenario
        $initialHead = & $gitExe -C $fixture rev-parse HEAD
        $lifecycleTask = $null
        if ($scenario -in @('RunNoTask', 'RunVerifyFailure', 'RunExitFailure', 'RunCommitFailure', 'RunFailed')) {
            $lifecycleTask = Join-Path $taskDirectory ($scenario + '-lifecycle.md')
            [IO.File]::WriteAllText($lifecycleTask, ('lifecycle task ' + $scenario), (New-Object Text.UTF8Encoding($false)))
        }
        $env:CODEX_BATCH_WORKTREE_EXIT = '0'
        if ($scenario -eq 'RunVerifyFailure') { $env:CODEX_BATCH_WORKTREE_EXIT = '9' }
        if ($scenario -eq 'RunNoTask') {
            $result = Invoke-Prepare -Source $fixture -Scenario $scenario -Model 'gpt-6-astra' -ReasoningEffort 'high' -TaskFile $lifecycleTask
        }
        elseif ($scenario -eq 'RunArgumentIsolation') {
            $result = Invoke-Prepare -Source $fixture -Scenario $scenario -Model $env:FIXTURE_INJECTION_MODEL -ReasoningEffort 'medium'
        }
        elseif ($scenario -eq 'RunTaskFile') {
            $result = Invoke-Prepare -Source $fixture -Scenario $scenario -TaskFile $taskPath
        }
        elseif ($null -ne $lifecycleTask) {
            $result = Invoke-Prepare -Source $fixture -Scenario $scenario -TaskFile $lifecycleTask
        }
        else { $result = Invoke-Prepare -Source $fixture -Scenario $scenario }
        $batchPath = Get-FixtureWorktree $fixture
        $records = Get-FixtureRecords $fixture
        $summary = Get-Content -LiteralPath (Join-Path $records 'summary.json') -Raw | ConvertFrom-Json
        $finalHead = & $gitExe -C $batchPath rev-parse HEAD
        $selectedExecutables = @(Get-Content -LiteralPath $env:FIXTURE_CLI_ARGS_PATH |
            Where-Object { $_.StartsWith('FIXTURE_STUB_PATH:') } |
            ForEach-Object { $_.Substring('FIXTURE_STUB_PATH:'.Length) })
        Assert-Test ($selectedExecutables.Count -eq 2 -and
            @($selectedExecutables | Select-Object -Unique).Count -eq 1 -and
            $selectedExecutables[0] -ceq $primaryCodex -and
            $summary.CodexExecutable -ceq $primaryCodex) "$scenario catalog and exec use the same selected executable"
        $execArgumentsPath = $env:FIXTURE_CLI_ARGS_PATH + '.exec'
        Assert-Test (Test-Path -LiteralPath $execArgumentsPath) "$scenario stub exec evidence exists; runner output: $($result.Output)"
        $encodedArguments = @(Get-Content -LiteralPath $execArgumentsPath)
        $actualArguments = @($encodedArguments | ForEach-Object { [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($_)) })
        $modelIndex = [Array]::IndexOf($actualArguments, '--model')
        $configIndex = [Array]::IndexOf($actualArguments, '--config')
        Assert-Test ($actualArguments[0] -ceq 'exec' -and $modelIndex -ge 0 -and $configIndex -ge 0) "$scenario receives structured exec arguments"
        if ($scenario -eq 'RunNoTask') {
            Assert-Test ($actualArguments[$modelIndex + 1] -ceq 'gpt-6-astra' -and
                $actualArguments[$configIndex + 1] -ceq 'model_reasoning_effort=high' -and
                $summary.Model -ceq 'gpt-6-astra' -and $summary.ReasoningEffort -ceq 'high') 'Explicit model and reasoning override reaches stub and summary'
        }
        elseif ($scenario -eq 'RunArgumentIsolation') {
            Assert-Test ($actualArguments[$modelIndex + 1] -ceq $env:FIXTURE_INJECTION_MODEL -and
                $actualArguments[$configIndex + 1] -ceq 'model_reasoning_effort=medium' -and
                $actualArguments.Count -eq 13 -and -not (Test-Path -LiteralPath $injectionSentinel)) 'Model remains one argument and cannot inject a PowerShell command'
        }
        else {
            Assert-Test ($actualArguments[$modelIndex + 1] -ceq 'gpt-5.6-sol' -and
                $actualArguments[$configIndex + 1] -ceq 'model_reasoning_effort=medium' -and
                $summary.Model -ceq 'gpt-5.6-sol' -and $summary.ReasoningEffort -ceq 'medium') "$scenario receives default model and reasoning; args=$($actualArguments -join '|'); summary=$($summary.Model)/$($summary.ReasoningEffort)"
        }
        if ($scenario -eq 'RunTaskFile') {
            $stdinPrompt = Get-Content -LiteralPath $env:FIXTURE_STDIN_PATH -Raw -Encoding UTF8
            $normalizedStdinPrompt = $stdinPrompt -replace "`r`n", "`n"
            $normalizedTaskText = $taskText -replace "`r`n", "`n"
            Assert-Test ($normalizedStdinPrompt.Contains('# Single bounded batch authorization') -and
                $normalizedStdinPrompt.Contains('NO_ELIGIBLE_TASK')) 'Formal stub stdin contains the fixed prompt and result contract'
            Assert-Test ($normalizedStdinPrompt.Contains($normalizedTaskText)) "Formal stub stdin contains the exact decoded task snapshot after newline normalization; stdin tail=$($stdinPrompt.Substring([Math]::Max(0, $stdinPrompt.Length - 240)))"
            Assert-Test ($stdinPrompt.Contains($taskHash)) 'Formal stub stdin contains the validated task hash'
            Assert-Test (-not (Test-Path -LiteralPath (Join-Path $batchPath 'task-injection.txt'))) 'Task shell metacharacters do not execute a command'
            Assert-Test ($summary.TaskSha256Before -ceq $taskHash -and
                $summary.TaskSha256BeforeExec -ceq $taskHash -and $summary.TaskSha256After -ceq $taskHash -and
                $summary.TaskSha256BeforeCommit -ceq $taskHash -and $summary.TaskSha256Finally -ceq $taskHash -and
                $summary.TaskRecordSha256 -ceq $taskHash) 'Formal TaskFile run records every stable integrity checkpoint'
        }
        if ($scenario -in @('RunCompleted', 'RunTaskFile', 'RunArgumentIsolation')) {
            Assert-Test ($result.Code -eq 0 -and $summary.Result -eq 'COMPLETED' -and $finalHead -ne $initialHead) "Outer commit succeeds: $($result.Output)"
            Assert-Test ((& $gitExe -C $batchPath log -1 --format=%s) -eq ('Complete bounded batch ' + $stamp)) 'Fixed outer commit message'
            Assert-Test ((& $gitExe -C $batchPath diff-tree --no-commit-id --name-only -r HEAD) -eq 'docs/LEARNING_LOG.md') 'Only verified file committed'
            Assert-Test (-not (& $gitExe -C $batchPath status --porcelain)) 'Committed batch clean'
        }
        elseif ($scenario -eq 'RunNoTask') {
            Assert-Test ($result.Code -eq 0 -and $summary.Result -eq 'NO_ELIGIBLE_TASK' -and $finalHead -eq $initialHead) "No-task safe success: $($result.Output)"
            Assert-Test (-not (& $gitExe -C $batchPath status --porcelain)) 'No-task clean, no repository records or learning-log edits'
        }
        else {
            Assert-Test ($result.Code -ne 0 -and $finalHead -eq $initialHead) "$scenario refuses commit: $($result.Output)"
            if ($scenario -in @('RunNoTaskDirty', 'RunExtra', 'RunExpectedMismatch')) {
                Assert-Test ($summary.Result -eq 'FAILED_POLICY') "$scenario reports FAILED_POLICY"
            }
            if ($scenario -eq 'RunCommitFailure') {
                Assert-Test ($summary.Error.Contains('Simulated outer commit failure') -and (Test-Path -LiteralPath $batchPath) -and (Test-Path -LiteralPath $records)) 'Commit failure preserves worktree and Records'
            }
            if ($scenario -eq 'RunProtected') {
                Assert-Test ($null -eq $summary.VerifyExitCode -and $summary.Result -eq 'FAILED_POLICY') 'Altered verification infrastructure is not executed'
            }
        }
        if ($scenario.StartsWith('RunSource')) {
            Assert-Test ($result.Code -ne 0 -and $summary.Result -eq 'FAILED_POLICY' -and
                $finalHead -eq $initialHead) "$scenario source interference is FAILED_POLICY without committing"
            Assert-Test ((Test-Path -LiteralPath $batchPath) -and (Test-Path -LiteralPath $records)) "$scenario preserves worktree and Records"
            Assert-Test (-not $summary.SourceUnchanged -and $summary.Error.Contains('Source')) "$scenario source interference detected without committing"
            if ($scenario -eq 'RunSourceFinally') {
                Assert-Test ($summary.Error.Contains('Source working tree must be clean.') -and $null -eq $summary.SourceSummaryError) 'RunSourceFinally preserves the concrete integrity reason without a summary collection error'
                Assert-Test ((Test-Path -LiteralPath (Join-Path $fixture 'source-finally-untracked.txt')) -and
                    (& $gitExe -C $fixture status --porcelain).Contains('?? source-finally-untracked.txt')) 'RunSourceFinally leaves source drift untouched'
            }
        }
        else {
            Assert-Test ((& $gitExe -C $fixture branch --show-current) -eq 'master' -and (& $gitExe -C $fixture rev-parse HEAD) -eq $initialHead -and -not (& $gitExe -C $fixture status --porcelain)) "$scenario source branch HEAD status unchanged"
        }
        Assert-Test (Test-Path -LiteralPath (Join-Path $records 'result.json')) "$scenario external result evidence retained"
        $releaseTask = if ($scenario -eq 'RunTaskFile') { $taskPath } else { $lifecycleTask }
        if ($null -ne $releaseTask) {
            [IO.File]::WriteAllText($releaseTask, 'released after runner exit', (New-Object Text.UTF8Encoding($false)))
            Remove-Item -LiteralPath $releaseTask -Force
            Assert-Test (-not (Test-Path -LiteralPath $releaseTask)) "$scenario releases TaskFile on its result path"
        }
        Pass-Test "Outer finalization: $scenario"
    }
    $audit = Get-Content -LiteralPath (Join-Path $testRoot 'commands.log') -Raw
    Assert-Test (-not $audit.Contains('add -A')) 'No blanket staging'
    Assert-Test ($audit.Contains('FIXTURE_STUB_RESOLUTION')) 'All Codex command resolution redirected to fixture executable'
    Assert-Test (-not ($audit -match '(?m)(^|\s)(merge|push|reset|clean|restore|checkout|rebase)(\s|$)')) 'No forbidden Git operations'
    Pass-Test 'Sentinel audit: no Codex, merge or push'
    if ($CheckSetupBranch) {
        $projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
        Assert-Test ((& $gitExe -C $projectRoot branch --show-current) -eq 'codex/setup-bounded-batch-runner-20260911-0228') 'Expected setup branch before read-only rejection test'
        $headBefore = & $gitExe -C $projectRoot rev-parse HEAD
        $statusBefore = @(& $gitExe -C $projectRoot status --porcelain)
        Assert-Rejected (Invoke-Prepare $projectRoot) 'Source branch must be master'
        Assert-Test ((& $gitExe -C $projectRoot rev-parse HEAD) -eq $headBefore) 'Setup HEAD preserved'
        Assert-Test ((@(& $gitExe -C $projectRoot status --porcelain) -join "`n") -eq ($statusBefore -join "`n")) 'Setup working tree preserved'
        Pass-Test 'Real setup branch safely rejected before verification or writes'
    }
    Write-Host "SELF TEST PASS: $passed/$passed"
}
finally {
    $env:CODEX_BATCH_VERIFY_LOG = $previousVerifyLog
    $env:CODEX_BATCH_WORKTREE_EXIT = $previousWorktreeExit
    $env:LOCALAPPDATA = $previousLocalAppData
    $env:FIXTURE_CLI_ARGS_PATH = $previousCliArgsPath
    $env:FIXTURE_INJECTION_MODEL = $previousInjectionModel
    $env:FIXTURE_STUB_POWERSHELL = $previousStubPowerShell
    $env:FIXTURE_STUB_SCRIPT = $previousStubScript
    $env:FIXTURE_STDIN_PATH = $previousStdinPath
    $env:FIXTURE_TASK_FILE = $previousTaskFile
    if ($testReparseDirectory -and (Test-Path -LiteralPath $testReparseDirectory)) {
        $reparseItem = Get-Item -LiteralPath $testReparseDirectory -Force
        if (-not ($reparseItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            -not $reparseItem.FullName.StartsWith($testRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Unsafe test reparse cleanup path.'
        }
        [IO.Directory]::Delete($reparseItem.FullName)
    }
    if (Test-Path -LiteralPath $testRoot) {
        $resolved = (Resolve-Path -LiteralPath $testRoot).Path
        if (-not $resolved.StartsWith($tempRoot + '\', [StringComparison]::OrdinalIgnoreCase) -or
            (Split-Path $resolved -Parent) -ne $tempRoot -or
            (Split-Path $resolved -Leaf) -notmatch '^codex-bounded-test-[0-9a-f]{32}$' -or
            $resolved -eq 'D:\Code\TradingPractice') { throw 'Unsafe TEMP cleanup path.' }
        $items = @((Get-Item -LiteralPath $resolved -Force)) + @(Get-ChildItem -LiteralPath $resolved -Recurse -Force)
        if (@($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -gt 0) {
            throw 'TEMP cleanup refused: reparse point found.'
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
        Write-Host "TEMP cleanup: $resolved; exists=$(Test-Path -LiteralPath $resolved)"
    }
}
