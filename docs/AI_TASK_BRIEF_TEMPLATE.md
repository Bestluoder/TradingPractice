# AI Task Brief: `<task title>`

> Fill in every applicable section before asking Codex to implement the task. Replace examples and placeholders with facts. If a product decision is unresolved, record it under Open Questions and authorize analysis only. `AGENTS.md` and the repository safety policies remain authoritative.

## Goal（目標）

<!-- Describe one observable outcome and why it matters. Avoid combining unrelated features. -->

- Desired outcome: `<what should become possible or correct>`
- User or business value: `<why this change is needed>`

## Requirement Source（需求來源）

- Request owner: `<person or role>`
- Source: `<conversation, issue, specification, or file path>`
- Task type: `<Type A behavior / Type B test / Type C refactor / Type D documentation or automation>`

## Current Behavior（目前行為）

<!-- State verified behavior, not assumptions. Include the smallest useful code/test evidence. -->

- Trigger or input: `<current trigger>`
- Actual result: `<what happens now>`
- Evidence: `<file path, class/member, test name, or reproduction steps>`
- Gap: `<difference between current and desired behavior>`

## Product Rules（產品規則）

<!-- List decisions in priority order. State allowed transitions, repeated actions, and undefined values when relevant. -->

1. `<rule>`
2. `<rule>`
3. `<rule or precedence between competing rules>`

## Inputs and Outputs（輸入與輸出）

| Item | Type / Format | Valid example | Required behavior |
|---|---|---|---|
| Input | `<type and constraints>` | `<example>` | `<how it is interpreted>` |
| Output | `<return value, state, event, or UI result>` | `<example>` | `<observable result>` |

## Error Handling and Edge Cases（錯誤處理與邊界案例）

| Condition | Expected result | State/data after failure | Error priority |
|---|---|---|---|
| `<invalid or boundary case>` | `<return, message, or exception>` | `<unchanged or explicit change>` | `<1, 2, 3... when several inputs are invalid>` |

- Repeated operation: `<idempotent result or explicit rejection>`
- Undefined enum/value: `<required behavior>`
- Exception policy: `<which exceptions are expected, or “must not throw”>`

## Non-goals（不在範圍）

- `<feature, layer, or behavior that must remain unchanged>`
- `<follow-up work intentionally deferred>`

## Acceptance Criteria（驗收條件）

<!-- Use observable Given/When/Then or equivalent statements. Each item should map to a meaningful test or inspection. -->

1. Given `<starting state>`, when `<action>`, then `<observable result>`.
2. Given `<invalid or boundary state>`, when `<action>`, then `<failure behavior and preserved state>`.
3. Existing behavior `<named behavior>` remains unchanged.
4. Relevant tests pass; `verify.cmd` reports BUILD PASS, all tests PASS, FINAL PASS, and exit 0.
5. `git diff --check` passes and Reviewer reports zero high-, medium-, and low-risk findings.

## Expected Files（預計檔案）

<!-- List every file allowed to change, including tests and LEARNING_LOG. Mark new files explicitly. -->

- `<path>` — `<modify/add; purpose>`
- `docs/LEARNING_LOG.md` — `modify; record implementation and verification evidence`

Any file not listed above requires explicit scope approval before it is changed.

## Authorization Boundaries（授權界線）

- Public API changes: `<none, or exact approved signature>`
- Data/schema/serialization changes: `<none, or exact approved change>`
- Package, framework, platform, or project-file changes: `<none, or exact approved change>`
- UI, ViewModel, Command, or architecture changes: `<none, or exact approved change>`
- File creation, deletion, or rename: `<none, or exact approved paths>`
- Git actions authorized: `<branch / commit / merge / push; name each allowed action>`
- External files, network, credentials, or system settings: `<none, read-only, or exact approved access>`
- Sandbox or repository/launcher safety-policy exceptions: `None. This brief cannot authorize these exceptions.`

## Verification Plan（驗證計畫）

- RED evidence required: `<Yes for Type A / No with reason for Type B, C, or D>`
- Read-only explorer: `<Required before Type A implementation / Not applicable with reason>`
- Pre-change baseline evidence: `<Required for Type C / Not applicable with reason>`
- Focused test command: `<command or Not applicable>`
- Full verification: `.\verify.cmd`
- Diff check: `git diff --check`
- Independent review: `trading_reviewer`

## Open Questions and Readiness（未決問題與就緒檢查）

- Open product decisions: `<None, or list decisions that block implementation>`
- [ ] Goal and current behavior are both concrete.
- [ ] Product rules, error priority, and edge cases are decided.
- [ ] Acceptance criteria are testable.
- [ ] Expected Files includes every intended production, test, and documentation file.
- [ ] Public API and other sensitive changes are explicitly authorized or marked none.
- [ ] Type A explorer and Type C pre-change baseline requirements are recorded when applicable.
- [ ] Non-goals and Git authorization are explicit.
- [ ] No statement conflicts with `AGENTS.md` or repository safety policies.

Implementation authorization: `<Approved / Analysis only / Not yet approved>`

> When using this brief as a bounded-batch `-TaskFile`, save the completed brief as the approved task file. The launcher validates and snapshots that file; the fixed prompt and safety policies still take precedence.
