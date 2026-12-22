# Bounded Batch Run

> Phase B launcher mode: use these evidence fields in the final JSON `Evidence` array;
> do not create this document inside the repository. The outer launcher records the result
> and final commit in external Records. A clean `NO_ELIGIBLE_TASK` creates no commit and
> does not update LEARNING_LOG. The general per-task commit fields below apply to manual batches.

## Batch goal

<!-- State the user-approved outcome. -->

## Branch and starting point

- Branch: `codex/batch-YYYYMMDD-HHMM`
- Starting commit: `<commit hash>`

## Limits

- Task limit: 3 small tasks
- Time limit: 60 minutes

## Task list and status

| # | Task | Status |
|---|---|---|
| 1 | `<task>` | Not started |
| 2 | `<task>` | Not started |
| 3 | `<task>` | Not started |

### Task details

For each task, record:

- Task Type: `A` / `B` / `C` / `D`
- Baseline Evidence:
- Acceptance criteria:
- Production Code Changed: `Yes` / `No`
- Expected Files:

## Acceptance criteria

- `<criterion>`

## RED evidence

- Required only for Type A; for Type B/C/D write `Not required`.
- Command:
- Result:
- Failure evidence:

## Existing Behavior Evidence (Type B)

- Real production path exercised:
- Input and expected result:
- Why this is not duplicate coverage:

## GREEN evidence

- Command: `.\verify.cmd`
- Build:
- Tests:
- Final result:

## GREEN/Final Evidence

- Build/Test result:
- `git diff --check`:

## Commits

- `<commit hash>` — `<message>`
- List every task commit. The current documentation commit may be recorded by the final Git log and report instead of its own content.

## Final verification

- Branch:
- Build/Test:
- `git diff --check`:
- Working tree:

## Incomplete work and blocking reason

- None / `<describe unfinished task or blocker>`

## Stop Reason

- None / `<record the bounded-mode stop or blocking reason>`
