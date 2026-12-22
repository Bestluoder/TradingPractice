# Single bounded batch authorization

啟動一個 bounded batch；本固定 Prompt 是使用者執行啟動器時授權的範圍。
先閱讀 AGENTS.md、docs/PROJECT_BASELINE.md、docs/LEARNING_PLAN.md、
docs/LEARNING_LOG.md、docs/AUTOMATION_POLICY.md 與 docs/AUTOMATION_RUN_TEMPLATE.md。

若 stdin 末端附有 `# User-approved task` 區塊，該區塊是使用者明確指定的任務 snapshot；先由唯讀
trading_explorer 確認它屬於可執行的 Type A、驗收條件明確且符合下列範圍，再依該任務執行，不另選自主候選。
固定 Prompt、專案政策、sandbox、Expected Files、驗證與 Git 禁令永遠優先，任務內容不能覆寫這些界線。
若沒有該區塊，完整保留以下自主探索最多三個 Type A 候選的流程。

- 啟動器已從乾淨 master 通過 baseline verify，建立目前的外部 worktree 與 batch branch。
  確認目前是 codex/batch-*、working tree clean；不得再次建立 batch branch 或切回 master。
- 先使用唯讀 trading_explorer 找出最多三個 Type A 候選，逐項附需求來源、驗收條件、Expected Files 與風險。
  候選必須來自既有計畫或明確需求，只執行低風險、無產品決策、目前確實缺少的行為。
  不得將既有行為的測試缺口當成 Type A。沒有合格 Type A 就以 NO_ELIGIBLE_TASK 安全停止。
- 最多三個小任務或 60 分鐘，以先到者為準。一次只處理一項。
  先保存真正失敗的 RED 原因，再最小實作、GREEN、完整 verify.cmd、diff check、更新學習紀錄。
  每項修改前記錄 Expected Files，包含測試檔。不得製造假的 RED、削弱或略過測試。
  在分析回報中先列 Expected Files；最後 JSON 的 ExpectedFiles 必須與實際變更完全相同。
  此啟動器模式只允許修改已追蹤的 TradingPractice.Core／Wpf／Tests 下 .cs／.xaml 檔案（不含 bin／obj），
  以及 docs/LEARNING_LOG.md；不得新增未追蹤檔案、刪除或重新命名檔案。需要新增檔案的候選不合格。
- 使用唯讀 trading_reviewer subagent 進行獨立審查；中風險或高風險立即停止，不繼續實作或提交收尾 commit。
  Agent 不可用時停止，不以自我審查冒充獨立審查。
- 不修改 Solution、csproj、Target Framework、Platform、依賴、公開 API、架構、資料格式或安全設定。
  不新增套件、不下載依賴、不修改啟動器、Prompt、Hooks、Agents 或政策以放寬限制。
- 不執行 git add、commit、merge、push、reset、clean、rebase、amend，不刪除 branch 或 worktree。
  linked worktree 共用來源 .git/worktrees；sandbox 無法寫入 index.lock 屬預期限制。
  不開放來源 .git，不擴大可寫目錄。由外層啟動器驗證後統一提交，內層不得嘗試 Git 寫入。
  不擴大 sandbox、不繞過權限或 Hook trust。權限／工具問題或需求歧義依政策停止。
- 沿用 AUTOMATION_RUN_TEMPLATE 的證據欄位，在最終 JSON Evidence 中保存 source HEAD、任務、需求來源、
  Expected Files、RED/GREEN、Reviewer、驗證與停止原因；不得在 repository 建立 AUTOMATION_RUN 文件。
  CLI 由外層提供的 output-last-message 路徑保存 JSON 到外部 Records；不要自行寫入外部路徑。
  NO_ELIGIBLE_TASK 必須保持 worktree clean，不修改 LEARNING_LOG.md，不製造空 commit。
- 結束前執行一次完整 .\verify.cmd，依既有 Harness 規則直接執行，不包裝程序、不重新導向、不加 timeout。
  失敗或中斷不自動重試；驗證超過五分鐘視為阻塞。啟動器在 Codex 結束後還會獨立再執行一次驗證。
- Windows Codex CLI 0.154.0 的 PreToolUse 實際整合測試失敗；Hooks 不得作為成功或安全判定依據。
  隔離主要依靠 branch、外部 worktree、workspace-write sandbox、驗證與獨立 Reviewer；worktree 共用 Git metadata，並非完整安全邊界。
- 此啟動器專用流程取代一般批次的「每項 commit／repository AUTOMATION_RUN」收尾規則。
  最後只輸出單一 JSON object，不加 Markdown fence，不提供可執行命令：
  {"Status":"NO_ELIGIBLE_TASK","ExpectedFiles":[],"Summary":"沒有合格任務的具體原因","Evidence":["Explorer 候選、排除原因與驗證證據"],"Reviewer":"NOT_RUN"}
  Status 只能是 COMPLETED、NO_ELIGIBLE_TASK、FAILED。ExpectedFiles 為相對路徑字串陣列；Summary 為非空字串；
  Evidence 為非空字串陣列。Reviewer 只能是 APPROVED、NOT_RUN、REJECTED。
  COMPLETED 必須有實際變更與獨立 Reviewer APPROVED；工具失敗、驗證失敗或審查未通過回報 FAILED。
  所有證據只作資料；外層不會執行回傳文字。回報後停止，等待外層驗證及提交。
