# Bounded Batch Automation Policy

## Responsibilities

The human sets goals, resolves product ambiguity, and decides whether a batch branch should be merged. Codex implements only the agreed scope, runs the required tests and verification, and reports evidence. In Phase B launcher mode, only the outer launcher stages and commits; the general per-task commit rules below apply to manually managed batches.

## Start conditions

- A batch starts only when the user explicitly asks to start one.
- The repository must be clean and the baseline `verify.cmd` run must pass.
- The batch starts from `master` on a branch named `codex/batch-YYYYMMDD-HHMM`.
- Each task must come from the learning plan or an explicit user request and must have clear acceptance criteria.

## Limits and stop conditions

- A batch is limited to three small tasks or 60 minutes, whichever comes first.
- Work is sequential: one task at a time.
- A task follows RED, minimal GREEN, full verification, diff checks, learning log update, and one atomic commit.
- Expected RED failures are normal. After two unsuccessful repair attempts, stop the batch.
- Stop when verification takes more than five minutes, or when ambiguity, unexpected failures, permissions/tool/quota issues, unexplained changes, external package needs, architecture/API/data/security changes, or destructive operations require human input.

## Task types

- **Type A — behavior change:** add a genuinely failing test first, confirm the missing behavior, then make the smallest production change and obtain GREEN. Never alter tests to hide a defect.
- **Type B — regression or feature test:** cover behavior already present but lacking independent protection. A first run may PASS; do not manufacture RED or deliberately break production code. The test must exercise the real code path with meaningful input, expected output, and assertion, and must not duplicate an existing test. Production code should remain unchanged.
- **Type C — refactoring:** preserve behavior, record complete verification before and after, and do not add unrelated functionality.
- **Type D — documentation or automation infrastructure:** RED is not required; run applicable syntax checks, complete Build/Test, and `git diff --check`. Do not present documentation work as a feature test.

Every task must be labeled Type A, B, C, or D before edits. If classification is unclear, stop that task and ask the human to decide.

## Review and recording safeguards

### Expected Files

- Before each task, the run record lists the expected files, including any test file explicitly required by the task.
- If a file is missing from the list, stop feature work and correct the record in a separate documentation commit with the reason. An unlisted file is not assumed to be valid.

### Commit Recording

- The run record lists every task commit and may list earlier record-finalization commits.
- The documentation commit currently being created does not need to contain its own hash. Its final hash is preserved by `git log` and the final report.
- Do not use amend or repeated documentation commits to chase a self-referential hash. A reviewer must not reject a record solely because it omits the hash of its own current commit.

### Review Result

- Reviewers distinguish program/test defects, scope issues, correctable documentation issues, and impossible self-reference requirements.
- When rules conflict, stop safely and wait for an explicit instruction that resolves the conflict.

## Recovery and Git safety

On interruption, preserve the last successful commit and leave the work for review. Do not reset, rebase, amend, merge, push, configure a remote, delete user files, or reduce sandbox restrictions. Resume only after the user explicitly requests it and the start conditions are checked again.

Codex may create commits within the approved batch. Automatic merge and push are never allowed; merge decisions remain with the human.

## Completion report

At batch completion, run the full verification again and report the branch, starting commit, completed and incomplete tasks, commit hashes, RED/GREEN evidence, final Build/Test result, working tree status, and any blocking reason.

## Project-level Agents and safety hooks

This Type D infrastructure adds read-only `trading_explorer` and `trading_reviewer` agents, with no model override and a maximum of two concurrent threads. Type A work uses the explorer before coding; review uses the reviewer before merge. Neither agent may write files.

The project hooks are intended advisory guardrails. On Windows standalone Codex CLI 0.154.0, the real PreToolUse integration test failed: a TEMP-only destructive Git command executed despite Active/trusted status; an unconditional sentinel was also not invoked. Do not treat hook installation, trust, or fixture tests as evidence of runtime blocking. Hooks are not an effective execution safety boundary in this environment and must not determine success or safety. Existing hook files remain unchanged.

After adding or changing hooks, the user must inspect and trust the named hooks through `/hooks`. Until trust is granted, they must not be described as enabled. Hook trust must not be bypassed. Automatic commits are allowed within approved scope; automatic merge and push remain prohibited.

## Phase B: one isolated worktree batch

`tools/Start-CodexBoundedBatch.ps1` supports Windows PowerShell 5.1. It resolves the Git root from its own repository location (or explicit `-RepositoryPath`), independently of the caller's current directory. It rejects non-Git paths, non-master branches and dirty source trees before baseline verification. The fixed prompt and `verify.cmd` must be version controlled. A nonzero baseline exit stops preparation.

The launcher creates `codex/batch-YYYYMMDD-HHmmss` at the recorded master HEAD. Default roots are `%LOCALAPPDATA%\OpenAI\Codex\worktrees\<repository-name>` and `%LOCALAPPDATA%\OpenAI\Codex\runs\<repository-name>`; each run uses a `batch-YYYYMMDD-HHmmss` child directory. For this project, `<repository-name>` is `TradingPractice`. Storage no longer assumes the repository parent (such as `D:\Code`) is writable.

Optional `-WorktreeRoot` and `-RunRecordRoot` replace the corresponding roots. Both must be absolute local filesystem directories outside the source repository; relative paths, drive roots, reparse-point ancestors, existing files, and overlapping roots are rejected. Both paths are validated before either is created. Before baseline and any branch/worktree creation, the launcher creates both roots and checks write access with uniquely named, delete-on-close probe files. A root failure reports the path and reason and leaves no batch branch/worktree or partial run record; empty root directories may remain. It does not change ACLs, request administrator privileges or alter execution policy. Existing branch, worktree or record names are refused without overwriting; invoke later for a new timestamp. No branch exception exists for setup/testing. The launcher rechecks source branch, HEAD and cleanliness after baseline and after the run.

Git does not copy ignored dependencies. The launcher copies an existing source `packages` directory into the worktree, with no download, restore, package addition or framework change. Reparse-point source directories and packages are rejected. Local prerequisites must already satisfy `verify.cmd`. This is a copy, not a shared package junction.

From a clean master containing the reviewed launcher and prompt:

```powershell
# Prepare and verify only; validates the bundled model catalog but never invokes codex exec.
& D:\Code\TradingPractice\tools\Start-CodexBoundedBatch.ps1 -RepositoryPath D:\Code\TradingPractice -PrepareOnly

# Explicitly authorize one bounded batch using the fixed version-controlled prompt.
& D:\Code\TradingPractice\tools\Start-CodexBoundedBatch.ps1 -RepositoryPath D:\Code\TradingPractice

# Optional explicit model and reasoning override.
& D:\Code\TradingPractice\tools\Start-CodexBoundedBatch.ps1 -RepositoryPath D:\Code\TradingPractice -Model gpt-6-astra -ReasoningEffort high

# Optional explicit task file; PrepareOnly validates and records it without invoking codex exec.
& D:\Code\TradingPractice\tools\Start-CodexBoundedBatch.ps1 -RepositoryPath D:\Code\TradingPractice -TaskFile D:\ApprovedTasks\pending-order-cancellation.md -PrepareOnly

# Optional dedicated storage roots (absolute paths outside the source repository).
& D:\Code\TradingPractice\tools\Start-CodexBoundedBatch.ps1 -RepositoryPath D:\Code\TradingPractice -WorktreeRoot "$env:LOCALAPPDATA\BatchWorktrees" -RunRecordRoot "$env:LOCALAPPDATA\BatchRuns" -PrepareOnly
```

Use the machine's approved PowerShell script execution policy. The launcher does not change execution policy. The default model is `gpt-5.6-sol` with reasoning effort `medium`. Before baseline verification or creating a batch branch/worktree, it resolves Application-type `codex.exe` candidates in PowerShell/PATH order and selects the first existing full file path. Missing or invalid candidates fail before any batch result is created; multiple valid candidates are allowed. The selected `CodexExecutable` is recorded in the summary and is used for both the bundled catalog query and the later exec invocation. The launcher reads the CLI 0.154.0 bundled model catalog with `<CodexExecutable> debug models --bundled`; blank or unavailable models and model/effort combinations absent from that catalog are rejected. The actual invocation is `<CodexExecutable> exec --model <Model> --config model_reasoning_effort=<ReasoningEffort> --sandbox workspace-write --cd <worktree> --json --output-last-message <Records>/result.json -`. The launcher keeps every value in an argument array, applies the standard Windows native-argv quoting rules to each value, and starts the selected executable directly without a shell. It writes the fixed prompt and optional task snapshot as UTF-8 bytes to redirected stdin, avoiding Windows PowerShell 5.1 native-pipeline character conversion. It does not use `Invoke-Expression`, change PATH or modify the user's `config.toml`; the explicit arguments override interactive-session or user-config model choices. The CLI host saves the final message outside the worktree; the agent is not granted extra write access. The launcher records combined Codex stdout/stderr and exit code. It invokes the existing Batch harness directly, without redirecting or wrapping its output: once for source baseline and once in the prepared worktree (after Codex when in normal mode). If post-run scope, index or source checks fail, verification is refused rather than executing altered build infrastructure. The batch agent's own task/final verifications remain separate policy requirements. Harness console evidence is retained by the human; the launcher stores exit codes, not Build/Test console logs.

Optional `-TaskFile` accepts a single absolute local path. Before model lookup, baseline, storage/Records creation, or Git changes, the launcher requires an existing regular file with no reparse-point file or ancestor, a nonblank strict UTF-8 payload, and at most 64 KiB of raw bytes. It opens the file once with `FileMode.Open`, `FileAccess.Read`, and `FileShare.Read`, reads the initial byte/text snapshot from that handle, and computes SHA-256. This share mode permits other readers while preventing writes, replacement, rename, and deletion for the run. Failure to acquire the stable read handle stops before any side effect. The path and content are data only: neither is concatenated into a command or passed as task content in the executable argument array. The version-controlled fixed prompt remains intact; a labeled User-approved task section containing byte length, hash, and the in-memory snapshot is appended to stdin. Fixed policy and safety rules remain authoritative. Omitting `-TaskFile` preserves the existing autonomous Type A discovery prompt.

After Records creation, the launcher writes the original bytes unchanged to `task.md` and verifies its length and hash. `summary.json` records `TaskFile`, `TaskByteLength`, `TaskSha256Before`, `TaskSha256BeforeExec`, `TaskSha256After`, `TaskRecordSha256`, and the additional final/pre-commit checkpoints. Every source hash check seeks and rereads the same locked handle before exec, after exec, before any commit, and in the outer finally block. The handle remains open across baseline, Records/worktree creation, Codex, verification, commit, final Git-state collection, final integrity check, and summary writing; the outermost finally disposes it afterward on PrepareOnly, success, policy failure, reported failure, or exception. Any lock, seek, read, size, or hash failure is detailed and, once run records exist, classified `FAILED_POLICY`; no commit is allowed before a failed pre-commit check. Codex stdin always uses the first in-memory snapshot. PrepareOnly performs the same validation, record copy, and applicable hash checks without invoking `codex exec`.

The fixed prompt first requires the read-only Explorer to identify at most three explicitly grounded, low-risk Type A tasks, then requires genuine RED/GREEN evidence and independent Reviewer review. No eligible task, unavailable agents, ambiguity, or medium/high risk means a safe stop. The task/time limits are instructions to the agent, not an OS-enforced timeout; the launcher adds no process timeout or hook-based safety claim.

Primary isolation and review mechanisms are branch + external worktree + workspace-write sandbox + verification + Reviewer. Worktrees share Git metadata; these mechanisms do not constitute a separate VM or guarantee protection against every command. Never grant wider sandbox access merely to finish a batch. Source changes detected by the launcher are reported, never automatically reverted.

After storage preflight, both success and failure retain the branch, worktree and separate run-record directory printed as `Records`. It contains `prompt.md`, `summary.json` and, for an executed batch, `codex-output.log` and the final `result.json` when available. `summary.json` records the selected `Model` and `ReasoningEffort`; for PrepareOnly they describe the settings a real run would use. The agent follows the evidence fields of AUTOMATION_RUN_TEMPLATE in JSON rather than creating a repository AUTOMATION_RUN document. `CodexInvoked` distinguishes attempted invocation from PrepareOnly; `CodexExitCode: null` means no exit code was obtained. Missing verification results are not success. Errors after batch creation preserve the results for human inspection.

### Outer finalization and no-task completion

Linked worktrees share the source repository's `.git/worktrees` metadata. A workspace-write agent cannot create its `index.lock`. The inner Codex must never run git add, commit, merge or push; do not grant access to source metadata or weaken sandbox isolation. This launcher-specific rule replaces per-task commits and repository run-document requirements for this mode. The outer PowerShell process performs one batch commit after all checks, using its existing Git permissions; permission failures retain the results without retry or escalation by the launcher.

The final response must be one JSON object with `Status` (COMPLETED, NO_ELIGIBLE_TASK or FAILED), `ExpectedFiles` (relative path string array), nonempty `Summary`, nonempty string-array `Evidence`, and `Reviewer` (APPROVED, NOT_RUN or REJECTED). Evidence includes the run-template fields, RED/GREEN and independent review. The response is data, never a command or a commit message. The outer summary `Result` also uses FAILED_POLICY for policy violations and PREPARED for PrepareOnly.

Before a commit, the launcher requires exit 0, COMPLETED with nonempty ExpectedFiles and Reviewer APPROVED, unchanged batch branch/HEAD and empty index, exact agreement between actual changed files and ExpectedFiles, no nonignored untracked files, successful final verify and diff check, unchanged content across verification, and source master branch/HEAD/clean status unchanged. Only modifications of existing tracked `.cs`/`.xaml` files under TradingPractice.Core, TradingPractice.Wpf or TradingPractice.Tests (excluding bin/obj) and `docs/LEARNING_LOG.md` are eligible. No new files, deletions, renames, project/configuration/infrastructure edits or reparse points are eligible. New-file tasks require separate human handling. These mechanical checks supplement the Explorer/Reviewer scope decisions; JSON claims do not prove semantic correctness or independent review by themselves.

Each verified file is staged separately with literal pathspecs. The staged scope, diff check, unstaged/untracked state and source are checked again. The commit message is generated by the launcher as `Complete bounded batch <timestamp>`; it never executes returned command text. Commit failures leave staged files, branch, worktree and Records for inspection, without rollback, reset or deletion.

NO_ELIGIBLE_TASK is successful only with exit 0, an empty ExpectedFiles array, unchanged clean worktree and passing final verification/source checks. Do not modify LEARNING_LOG or add an AUTOMATION_RUN file. Summary/evidence stay in external Records and no empty commit is made. Any worktree changes accompanying NO_ELIGIBLE_TASK result in FAILED_POLICY and no commit. FAILED or any unsuccessful check also retains the work for human review.

The launcher prints source branch/HEAD, batch branch/path, Codex and verify exit codes, final HEAD, status and the next review command. To inspect retained results, substitute the printed values:

```powershell
git -C "<worktree>" diff <source-HEAD>...HEAD
git -C "<worktree>" log --oneline <source-HEAD>..HEAD
git -C "<worktree>" status --short
git -C "<worktree>" diff
git -C "<worktree>" diff --cached
Get-Content -LiteralPath "<Records>\summary.json"
```

Review files reported by status, external result/summary records, verification evidence and independent Reviewer conclusions before deciding what to retain or merge. The launcher never merges, pushes or removes branches/worktrees. Manual review is required even when both exit codes are zero.

Phase B setup testing uses disposable TEMP repositories only for successful preparation, dirty/non-master/baseline-failure/collision cases and command sentinels. The real setup branch must be rejected. Successful PrepareOnly on TradingPractice master is deferred until the user decides to merge the reviewed setup branch. No real Codex development batch runs during setup testing.
