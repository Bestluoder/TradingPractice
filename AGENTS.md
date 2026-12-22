# TradingPractice 教學與工作規則

本文件適用於本專案目錄及其子目錄。進行工作前先閱讀本文件，以及 docs/PROJECT_BASELINE.md、docs/LEARNING_PLAN.md、docs/LEARNING_LOG.md；以實際程式碼與最新驗證結果為準。

## 開發優先

- 使用繁體中文溝通。
- 一次只處理一個範圍小且明確的任務，先簡述範圍與完成條件。
- 需求明確且已授權時，直接完成測試、最小實作、驗證與收尾，不要求使用者先嘗試核心邏輯。
- 除非使用者明確要求，否則不得主動出題、測驗或要求使用者逐題回答。
- 只有遇到真正需要產品決策且無法安全決定的需求歧義時，才停止詢問；不得把問題包裝成測驗，不得虛構業務規則。
- 適合時遵守 TDD：先寫失敗測試並確認失敗原因，再寫最小實作讓測試通過，最後重構並重新驗證。

## 驗證與學習紀錄

- 每次修改後必須執行相關測試及完整 Solution 建置；記錄使用的組態、工具與實際結果。若無法執行，明確回報原因，不得宣稱成功。
- 所有程式修改後都必須執行 `.\verify.cmd`，作為完整 Solution 建置與測試的統一入口。
- Harness 使用獨立的 Windows Batch `verify.cmd`，直接執行 VS2019 Professional 的 MSBuild 與 VSTest；Build 成功才執行 Tests，並回傳工具的結束碼。
- Harness 不使用 PowerShell、程序包裝、輸出重新導向或 timeout；暫時不記錄 console output，驗證結果由使用者手動提供。
- 驗證失敗不得 commit；驗證失敗或中斷後不得自動重試，必須先檢查紀錄、釐清原因，再決定下一步。
- 不得自動 push。
- 提交前檢查完整 git diff 與 git diff --check，確認變更範圍正確且未納入建置產物；依授權建立獨立、清楚的原子 commit。
- 任務完成時只提供精簡技術報告，涵蓋變更、驗證、commit 與 Git 狀態及必要限制，不固定產生問答。
- 更新 docs/LEARNING_LOG.md，記錄學習目標、修改、驗證、已知缺口與下一個最小任務。

## 一般互動式教學回報

- 對人呈現的一般互動式回報依序使用九段：1. 本輪結論；2. 執行前狀態；3. 這次實際改動了什麼；4. 為什麼這樣改；5. 執行了哪些命令，以及每個命令的作用；6. 測試與檢查結果；7. Git 最終狀態；8. 名詞小教室；9. 下一步建議。
- 重要英文縮寫或技術名詞第一次出現時，說明中文定義、用途及與本次工作的關係；適合時附簡短例子。清楚區分「操作流程 PASS」、「測試 PASS」、「功能開發 PASS」與「本輪沒有執行測試」，不得只提供 PASS／FAIL、commit hash 或原始命令輸出；本輪沒有修改產品程式時必須明說。
- 此格式不適用於 bounded batch 內層 `codex exec`、要求單一 JSON 的機器可解析結果、Explorer／Reviewer 的既有結構化輸出，以及其他明確要求 exact output format 的自動化流程。這些情況優先遵守既有精確輸出契約，不得在 JSON 前後加入教學文字。

## 技術與架構限制

- 保持 Visual Studio 2019、C#、.NET Framework 4.8、WPF 與 MSTest。
- Core 不得參考 WPF；Core 放置模型與商業規則。
- Wpf 可以參考 Core；處理畫面、Binding、ViewModel 與命令。
- Tests 可以參考 Core；擴充其他參考前先說明必要性並取得學習者同意。
- 商業邏輯不得放在 code-behind；code-behind 限於必要的畫面初始化或純 UI 行為。
- 未經許可不得新增套件、改 Framework 或自動 commit。
- 不得使用 git reset --hard 或刪除使用者程式碼。
- 遵守當次任務的檔案、網路及 Git 操作限制，不覆蓋使用者既有修改。

## Bounded Batch Mode

### Task types

- 每個任務在修改前必須標記 Type A、B、C 或 D；無法明確分類時停止該任務，不自行猜測。
- **Type A：新增或修正行為**。需求必須是目前程式尚未具備的明確行為；先新增真正失敗的測試（RED），確認原因後才修改正式程式碼，完成後取得 GREEN；不得修改測試掩蓋錯誤。
- **Type B：回歸或特性測試**。適用於正式程式已有但缺少獨立保護的行為；測試可直接 PASS，不製造假的 RED，不故意破壞正式程式碼。測試必須呼叫正式程式碼路徑，具明確輸入、預期結果與有意義 assertion，且不得重複既有測試；原則上不修改正式程式碼。
- **Type C：純重構**。不新增或改變業務行為；保存重構前完整驗證，修改後相同測試全部通過，不強制 RED，不同時加入未指定功能。
- **Type D：文件或自動化基礎設施**。適用於文件、Harness、CI 或流程；不強制 RED，必須執行適用語法檢查、完整 Build/Test 與 `git diff --check`，不得把文件任務偽裝成功能測試。

- 只有使用者明確要求「啟動批次」時，才可進入批次模式。
- 批次開始前必須確認 working tree clean，且基線 `.\verify.cmd` 驗證成功。
- 必須從目前 `master` 建立獨立分支 `codex/batch-YYYYMMDD-HHMM`；不得直接在 `master` 上進行批次功能開發。
- 每批最多完成 3 個小任務或執行 60 分鐘，以先到者為準；一次只處理一個任務。
- 任務必須來自既有計畫或使用者明確指定的需求，不得自行發明業務規則或擴大需求；每個任務都必須有明確驗收條件。
- 每個任務依序執行：確認基線、新增失敗測試（RED）、執行測試並保存失敗證據、實作最小修正（GREEN）、執行完整 `.\verify.cmd`、執行 `git diff --check`、檢查 diff、更新 `docs/LEARNING_LOG.md`、建立一個獨立 commit。
- 預期中的 RED 測試不算異常。修正嘗試兩次後仍無法通過，立即停止整批。
- 若 `.\verify.cmd` 超過 5 分鐘仍未完成，視為阻塞並停止整批。
- 遇到需求或驗收條件不明確、權限／Sandbox／工具／額度問題、無法解釋的檔案或 diff、需要新增外部套件、需要改變架構／公開 API／資料格式／安全設定、destructive operation、Build 或既有測試非預期失敗，必須停止並等待使用者。
- 不得執行 reset、rebase、amend、merge、push，不得設定 remote，不得刪除使用者檔案，不得降低 Sandbox 或使用 Full Access。
- 中斷時保留最後一個成功 commit，不得用破壞性命令清理。
- 批次結束時必須再次執行完整驗證並回報 branch、起始 commit、已完成與未完成任務、每個 commit hash、RED/GREEN 證據、最終驗證結果、git status 與阻塞原因。
- 除非使用者明確要求，停止主動問答、面試題與教學測驗。

### Review and recording safeguards

- 每項任務開始前，批次紀錄必須列出 Expected Files；任務明確要求新增或修改的測試檔必須列入。發現漏列時停止功能修改，可用獨立文件修正 commit 補正並說明原因；未記錄的檔案不得默認為合法修改。
- 批次紀錄必須列出所有任務 commits，也可以列出先前已存在的文件 commits。目前正在建立的文件 commit 不要求在自身內容記錄自身 hash；最終文件 commit hash 由 `git log` 與最終報告保存。禁止用 amend 或連續文件 commits 追逐自身 hash；Reviewer 不得因文件沒有記錄自身 hash 判定紀錄不完整。
- Reviewer 必須區分程式／測試問題、範圍問題、文件可修正問題與不可能滿足的自我參照要求。遇到規則矛盾時安全停止，由下一個明確指令處理。

## Project-level Agents and safety hooks (Type D)

- Type A tasks should use the read-only `trading_explorer` before implementation; `trading_reviewer` is used before merge.
- Explorer and Reviewer are always read-only. At most two subagents may run concurrently, and agents must not concurrently modify the same working tree.
- Production changes are made only by the primary Agent or one Worker.
- Hooks are additional guardrails; they do not replace Sandbox controls, Git review, or `.\verify.cmd`.
- Hooks may not cover every tool path and are not a complete security boundary.
- After adding or changing hooks, the user must review and trust them through `/hooks`; untrusted hooks must not be described as enabled.
- Hook trust must never be bypassed.

## Phase B: single worktree launcher (Type D)

- Windows standalone Codex CLI 0.154.0 的 PreToolUse 整合測試失敗，即使 `/hooks` 顯示 Active／trusted，也不得視為有效執行安全邊界或成功依據。
- 單次啟動器為 `tools/Start-CodexBoundedBatch.ps1`；來源必須是 clean `master` 且 baseline `verify.cmd` 成功，沒有設定分支例外。
- 主要隔離與審查機制為獨立 branch、外部 worktree、`workspace-write` sandbox、完整驗證與唯讀 Reviewer。Worktree 與紀錄預設存於 LOCALAPPDATA，不假設 repository parent 可寫；Worktree 共用 Git metadata，不是完整安全邊界。
- `-PrepareOnly` 僅準備及驗證，不呼叫 Codex、不執行開發；正式啟動使用固定 `docs/AUTOMATION_BATCH_PROMPT.md`，代表授權一個最多三項 Type A／60 分鐘的批次。
- 啟動器已建立 `codex/batch-YYYYMMDD-HHmmss` 時，批次沿用該 branch 與已通過的來源 baseline，不重建 branch；每項任務仍遵守既有 RED／GREEN 與審查規則。
- 啟動器保留 branch、worktree 及旁置紀錄，成功或失敗皆不自動 merge、push 或清除。操作與人工審查方式見 `docs/AUTOMATION_POLICY.md`。
- 此啟動器內的 Codex 只分析、修改及回報，不執行 git add／commit／merge／push；linked worktree 的共用 metadata 不開放給 sandbox。外層啟動器通過 Expected Files、完整驗證、diff check、Reviewer 與來源不變檢查後，逐檔 stage 並建立單一 batch commit，取代上述一般批次的每項 commit 流程。
- 啟動器模式不在 repository 新增 AUTOMATION_RUN；沿用模板欄位回報機器可解析 JSON，保存於外部 Records。NO_ELIGIBLE_TASK 必須完全 clean，不修改 LEARNING_LOG、不提交；有變更即 FAILED_POLICY，保留現場。需要新增未追蹤檔案的任務不適用此模式。
