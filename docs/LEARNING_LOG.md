# 學習紀錄

## 完成後切換練習情境（2026-11-24，Type A）

- 使用者回報完成後無法改選情境。根因是 SelectedScenario、Begin 命令與 ComboBox 皆以 attempt 存在判定鎖定，完成後仍未解鎖。
- 本輪範圍：Wpf/ViewModels/MainWindowViewModel.cs、Wpf/MainWindow.xaml、三語 Strings、Tests/PracticeLifecycleViewModelTests.cs、Tests/LocalizationTests.cs 與本紀錄（Wpf/Tests 前綴為 TradingPractice.）。LocalizationTests 因新增三語說明鍵而納入，維持完整鍵集合檢查。未改 Core、MarketReplayLab 來源、履歷、專案參考或套件；保留原有 dirty，不提交、合併或推送。
- SelectedScenario 改為下一輪選擇，CurrentScenario 以既有 attempt 定義呈現任務、進度與結果。完成後選單與開始新練習解鎖，未完成仍鎖定。改選不清除舊完成結果；Begin 使用新選擇，重新練習使用原情境並同步選單。成功 Load 後才重設委託、狀態及 generation；失敗保留原結果與新選擇。排隊改選亦檢查原交易代次。三語加入兩種按鈕差異說明。
- 驗證：原基線 Debug 202/202。新增四個行為案例先確認 RED 202/206，失敗均在完成後改選被拒；實作後新增行為與真實 WPF 控制項測試通過，三語鍵集合測試因新鍵未列入失敗，補齊明確預期鍵後完整 Debug verify.cmd 206/206 FINAL PASS。Release MSBuild 零警告／零錯誤，VSTest 206/206；均 exit 0。
- 測試涵蓋真實轉接層與內建 CSV 完成後連續切換三情境、引導／自主結果保留、失敗載入保留證據、舊回報隔離、未完成不可改選，以及改選後重新練習仍重做原情境。既有 STA 測試載入實際 XAML 控制區並核對 ComboBox/Begin 啟用、選取綁定及新一輪重新鎖定。這是實際 WPF 控制項自動測試，不宣稱本輪人工操作完整桌面視窗。
- 唯讀 explorer 先確認根因及最小範圍，收尾比對本輪前快照後未發現需修正問題。Release 已更新，使用者重新開啟程式即可操作「完成 → 選另一情境 → 開始新練習」。


## 介面與操作流程精簡（2026-11-24，Type A）

- 目標：保留實際回報驅動的情境、引導／自主資格及正式 MarketReplayLab 轉接路徑，將一般操作集中到練習、輸入、八欄委託清單與固定回饋。保留原有 dirty；沒有提交、推送、切分支或修改履歷。
- 本輪修改：Wpf/MainWindow.xaml、Wpf/ViewModels/MainWindowViewModel.cs、Wpf/Resources/Strings.{en-US,zh-TW,ja-JP}.xaml、Tests/MainWindowViewModelTests.cs、Tests/LocalizationTests.cs、Tests/PracticeLifecycleViewModelTests.cs（以上專案目錄前綴均為 TradingPractice.）及本紀錄。既有 csproj 已包含這些檔案，無新增套件／參考。
- 移除主畫面隨機行情面板與其 VM timer、commands、quotes 專用接線；Core 舊模擬服務及其獨立測試保留。手動 CSV／開始／推進與完整診斷原因移到獨立維護診斷頁，沒有移除真正回放能力。「重設教學」不再有畫面入口；「重新練習」仍呼叫既有完整重開。IDs、次要時間、算術未成交量移入詳細資料；主清單待成交量綁定 ActiveRemainingQuantity。
- 新增三語短文案與練習中自動推進提示；目標、錯誤、正常回饋不隨 hints 隱藏。主區停用原因排除手動回放控制，但保留重新練習原因。沒有改送單資格、任務判定、回報套用或 generation 規則。
- TDD：基線 Debug 201/201。介面／隨機控制移除測試先 RED（203 中 2 失敗）；移除兩項只驗退役隨機 UI 的測試，原市場表頭測試改驗實際委託八欄三語表頭與資料身份。自動提示測試 RED（202 中 1 失敗）後 GREEN；唯讀審查指出重新練習原因遺漏，擴充同測試再 RED 201/202，修正後 GREEN 202/202。不是保留退役功能測試硬湊數量。
- 驗證：VS2019 MSBuild／VSTest，直接 cmd verify.cmd Debug 202/202；Release Build 零警告零錯誤、202/202。Release 使用 ignored artifacts/logs/verify-release-simplify.cmd 呼叫同工具，不改正式 harness。最初受限環境 SDK registry 查詢失敗，確認原因後用正常權限驗證；Release 首次工具命令引號錯誤未執行編譯，改用 batch 解決，沒有盲目重跑產品失敗。
- 實機：Release 真正 WPF 視窗選「Buy 10, fill 4, cancel 6」→開始→AAPL Buy 100/10 草稿→選取送出→自動成交4→取消→自動核對後續行情，顯示 Cancelled、成交4、取消6、待成交0與 Independent completion。全程未開診斷頁、未填 CSV／毫秒。重新練習後表格清空、Independent practice；途中開再關提示仍為 Guided practice。英文→繁中→日文切換，資格保持引導，八欄與主要操作均可見。正常關閉驗收視窗。最後追加的停用原因修正已由最新兩組態測試驗證，未另重跑整套 GUI；兩個簡單情境本輪未逐一人工完成，由現有正式路徑測試覆蓋，不宣稱全部 GUI 情境驗收。
- 唯讀審查：沒有發現交易／資格／generation 回歸；指出的重新練習停用原因已修正。MarketReplayLab 開始／結束 HEAD、status、diff、staged diff、tracked 及非 ignored untracked 檔案 SHA-256 完全一致（建置產物不列入來源比對）。
- 保留限制：維護診斷頁仍供排查使用；Core 隨機服務和內部教學重設 API 暫保留相容性，但沒有一般操作入口。沒有新增交易能力或替代撮合。後續若需要更全面展示驗收，可另逐一操作兩個簡單情境；本輪不擴充新功能。

## 練習微調最終驗收收尾（2026-10-15，Type D）

- 最後處理heartbeat：2026-10-15T07:19:58.733Z；已處理載入停用原因201/201完成回合。唯一可用primary剩餘91%，無用量或產品決策阻塞。本輪Expected Files僅本紀錄，沒有產品／測試修改。既有dirty保留；不提交、推送或切分支，不修改MarketReplayLab、履歷或AgentSessionTracker。
- 最新Release實機選固定情境、Begin後，CSV路徑非空、Loaded、Independent practice，Load停用說明實際顯示「Practice is active. Use Restart entire practice to reload.」，不再誤稱缺少路徑。使用正式computer-use截圖與accessibility驗證；初次操作幾何資訊不可用，重新擷取視窗後成功，不使用舊索引猜測。正常關閉驗收視窗。

| 本次功能與完成條件 | 實作位置（repository相對路徑） | 最新驗收證據 | 狀態／下一步 |
|---|---|---|---|
| 獨立／引導資格，提示用過不可藉關閉恢復 | TradingPractice.Core/Integration/PracticeAttempt.cs；TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs | PracticeAttemptTests；PracticePresentation_TracksQualificationWithoutChangingTradingState；07:08實機途中開關提示後引導完成 | 已驗收，無後續開發 |
| 完整成功重開才重設，失敗及舊通知不得污染新一輪 | MainWindowViewModel.RestartPractice與generation邊界 | OnlyFullSuccessfulRestartResetsEligibility_ScenarioAndTeachingResetCannotBypass、OldQueuedHintsReportsAndResetNotificationReentryCannotPolluteNewAttempt、FixedFixtureLoadFailure_PreservesPathTradingAndAttempt；07:08日文實機重開恢復自主練習 | 已驗收 |
| 任務參數不作送單資格，保留一般交易規則 | MainWindowViewModel通用送單路徑；TutorialScenarioDefinition／TutorialSession獨立判定目標 | PracticeMismatch_AllowsOrdinarySendWithoutCompletingTask、GeneralModeAndTeachingOnly_KeepOrdinarySubmissionRules、RealCsv_OtherValidOrderConsumesLiquidity_TaskDoesNotFalselyComplete | 已驗收，允許偏離但不假造完成 |
| 固定來源自動準備、真正接受後推進、取消後驗證不再成交 | MainWindowViewModel.QueuePracticeReplay；既有Samples/partial-fill-cancel.csv與adapter | PracticeAutoReplay_WaitsForAcceptedAndCancelledReports_UsesFixedElapsedOnce、RealCsv_AttemptCompletesOnlyAfterLaterTick_AndHintsCannotRestoreEligibility；07:03獨立完成及07:08引導完成實機均10／4／6／6／0 | 已驗收 |
| 三語入口、任務／正常回饋可見，提示步驟可隱藏，語言不改交易 | TradingPractice.Wpf/MainWindow.xaml；Resources/Strings.en-US.xaml、Strings.zh-TW.xaml、Strings.ja-JP.xaml | ActualPracticePanel_BindsEntryAndKeepsTaskVisibleWithoutSteps、LanguageSwitch_DoesNotTurnTaskDifferencesIntoSendRestrictions；07:08英文→繁中→日文保持同一TP-1與數量、選取、回放 | 已驗收 |
| 實際結果偏離提示與正確載入停用原因 | MainWindowViewModel.PracticeOutcomeText／DisabledActionReasons | PracticeOutcome_UsesAppliedProjectionAndLocalizedFeedbackWithoutHints、ActivePractice_LoadReasonExplainsRestart_NotMissingPath；本輪最新Release確認停用說明 | 已驗收 |

- 以上只關閉本次TradingPractice練習微調，不代表重新驗收所有既有履歷功能或MarketReplayLab。已接受限制：自動開始後不能新增送單；開始前多單共用行情量，目標結果並非保證；沒有額外退出練習語意或情境編輯器。一般模式與其他非固定情境既有流程保留。真實舊通知競態由自動化測試驗證，不宣稱GUI可人工觸發所有競態。
- 本輪收尾直接cmd.exe verify.cmd完整Debug201/201、FINAL PASS；VS2019 MSBuild完整Release零警告零錯誤、VSTest Release201/201，全部exit0；git diff --check通過。正式automation_update已回傳tradingpractice狀態PAUSED；一次提醒tradingpractice-2原已PAUSED且不重建。下一步無自動任務，不擴充舊履歷／其他功能。

## 練習中載入停用原因修正（2026-10-15，Type A）

- 監看2026-10-15T07:14:58.690Z已處理三語／提示／重開實機回合；唯一可用primary剩餘92%。保留兩庫dirty，沿已讀適用規則；唯讀trading_explorer先核實CanLoadReplay原有!IsPracticeActive，但顯示分支漏判。Expected Files／實際七檔：Wpf/ViewModels/MainWindowViewModel.cs、Wpf/Resources/Strings.en-US.xaml／Strings.zh-TW.xaml／Strings.ja-JP.xaml、Tests/PracticeLifecycleViewModelTests.cs、Tests/LocalizationTests.cs及本紀錄（Wpf／Tests前綴均為TradingPractice.）。主Agent唯一寫入。
- 最小修正僅DisabledActionReasons在unavailable之後、Orders／pending／path之前判斷IsPracticeActive，使用新三語Teaching_PracticeActive提示完整重開；沒有修改CanExecute、一般模式、Core、adapter或撮合。環境不可用／Dispose／busy仍優先顯示原原因，不新增退出練習語意。
- 新增三語ActivePractice_LoadReasonExplainsRestart_NotMissingPath：非練習有路徑時可Load、Begin後無單／已有草稿／完整重開後均顯示明確練習原因，且disabled Load不改Order與教學Progress；資源完整性測試列入新key。RED完整建置成功，198/201通過、3失敗，為新訊息斷言不符合舊顯示；確認顯示漏分支後才改產品碼。GREEN直接cmd.exe verify.cmd完整Debug201/201；VS2019 MSBuild完整Release零警告零錯誤、VSTest201/201、exit0。git diff --check通過。
- 本輪未再次開視窗，上一輪實機已驗證交易、提示、三語及重開；最新訊息有三語測試，但不能宣稱最新訊息已實機驗收。下一個最小收尾：實際確認新載入停用文字，對照本次練習範圍及最新證據，確認無必要缺口後停用本次監看；不重新開啟舊履歷工作。無人類決策阻塞、無提醒計數。未提交／推送／切分支，不修改MarketReplayLab、履歷或AgentSessionTracker。

## 提示、三語與重開實機驗收（2026-10-15，Type D）

- 監看2026-10-15T07:08:28.602Z已處理英文獨立完成實機回合；唯一可用primary剩餘94%。沿用已讀規則與computer-use技能，檢查兩庫dirty，僅本紀錄為Expected Files／修改範圍；不修改產品或測試。啟動新Release視窗；第一次新視窗capture尚無accessibility，依技能重新選視窗後成功，未重用失效索引。
- 實際固定情境Begin、AAPL Buy100×10建立TP-1草稿；途中開提示顯示Guided practice、已完成1/5及送單下一步，證明提示關閉期間仍追蹤草稿。關閉提示，步驟隱藏而資格仍Guided。切繁中，TP-1／Pending／10／0／0／10／0保留，顯示引導練習。選列送出，自動部分成交4；切日文，選取及01:30:00虛擬時間、10／4／0／6／6保持，顯示ガイド付き練習。
- 日文介面取消後自動後續tick，實際截圖與accessibility核對キャンセル済み、10／4／6／6／0、01:30:01、Completed與ガイド付き完了。完整重開後保留日文及固定情境、清空訂單與虛擬時間、Loaded且未Started／Completed，資格恢復自主練習；提示維持關閉。以上是正式視窗操作，不是僅測試推定；正常關閉本輪視窗。
- 發現可自行修正的呈現缺口：Active練習完整重開後CSV路徑明明存在，Load停用原因仍顯示「CSVパスを入力してください」。實際停用應是練習進行中禁止手動載入，不是缺路徑。保留畫面證據，不擴大本輪改碼；下一個最小Type A任務為修正練習中Load停用原因三語文字及獨立回歸測試，不改CanExecute或交易規則。非人類決策阻塞，不計提醒次數。
- 最新程式仍沿用Debug／Release198/198基線；本輪文件收尾直接cmd.exe verify.cmd完整Debug建置與198/198通過、FINAL PASS、exit0，git diff --check通過；未重跑Release，無程式變更。未提交推送切分支，未修改MarketReplayLab、履歷或AgentSessionTracker。尚不宣稱整體完成，修正上述訊息後才進行最終範圍收尾。

## Release獨立練習實機驗收（2026-10-15，Type D操作紀錄）

- 監看2026-10-15T07:03:28.530Z已處理三語入口198/198完成回合；唯一可用primary剩餘95%。讀取適用規則、基線、計畫及最新紀錄，兩庫dirty保留。本輪Expected Files僅本紀錄，無產品／測試修改、不重做功能。使用computer-use技能正式sky工具啟動既有Release exe，未使用替代UI automation。
- 實際視窗選Buy 10, fill 4, cancel 6，提示關閉，按Begin new practice；顯示Independent practice、任務參數，步驟隱藏，情境選單鎖定且行情自動準備。輸入AAPL／Buy／100／10建立草稿，選列送出；無需手動Start或Advance，即顯示Partially Filled、原始10／成交4／取消0／未成交6／有效6，最後成交100、2026-09-14 01:30:00 UTC。
- 按Cancel Selected後自動處理後續tick，實際截圖及accessibility核對：Cancelled、10／4／6／6／0；虛擬時間01:30:01，Completed勾選，Send／Cancel／Advance停用，Independent completion；最後成交仍01:30:00、100。證據為本回合正式視窗截圖及狀態輸出，不是ViewModel測試。未觀察到缺陷，正常關閉本輪啟動視窗。
- 此小步只驗收英文標準單筆獨立完成，不宣稱途中提示、完整重開、三語切換均已實機驗收；下一小步補該操作矩陣。已接受通用送單決策不變；不限制任務參數。不新增阻塞／提醒、不提交推送切分支，不修改MarketReplayLab、履歷或AgentSessionTracker。
- 最新程式基線仍為前輪Debug／Release各198/198；本輪文件收尾直接cmd.exe verify.cmd完整Debug建置與198/198測試通過、FINAL PASS、exit0，git diff --check通過。沒有修改程式，未重跑Release測試；不把前輪結果冒稱本輪執行。

## 三語練習入口與資格呈現（2026-10-15，Type A）

- 監看2026-10-15T06:54:28.402Z已處理自動行情194/194完成回合，不重做；開工唯一可用primary剩餘96%。保留兩庫既有dirty；唯讀trading_explorer先盤點接點，主Agent唯一修改。無新增阻塞，舊決策維持解除。
- Expected Files／實際八檔：TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、TradingPractice.Wpf/MainWindow.xaml、TradingPractice.Wpf/Resources/Strings.en-US.xaml／Strings.zh-TW.xaml／Strings.ja-JP.xaml、TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、TradingPractice.Tests/LocalizationTests.cs、本紀錄。無新增套件、檔案或csproj調整。
- 正式畫面新增BeginPractice入口、PracticeStatusText資格與PracticeTaskText任務參數；任務、資格及一般回饋不受提示開關隱藏。教學步驟另置TeachingStepsPanel；練習中鎖定情境選擇。三語說明新一輪會清除委託／回放、途中開提示不能藉關閉恢復獨立資格，以及固定情境自動開始後不可新送單。沒有加入任務參數送單gate或改一般交易規則。
- 資格呈現先判斷已完成分類，再判斷提示使用紀錄；提示與語言切換皆正確通知。RED為新增測試後8個CS1061（缺PracticeStatusText／PracticeTaskText），建置失敗故未跑測試；最小實作後197/197，再新增正式XAML子樹STA繫結測試後198/198。三語案例驗證任務參數、狀態通知、資格不可恢復與完整重開；XAML測試驗證入口命令、情境鎖定、關閉提示仍顯示任務而隱藏步驟，並載入三份正式資源。
- 驗證：直接cmd.exe verify.cmd完整Debug Solution與198/198通過；VS2019 MSBuild完整Release零警告零錯誤、VSTest完整Release198/198，exit0。此為測試與繫結證據，尚未操作實際視窗，不宣稱GUI驗收。收尾檢查git diff --check與兩庫既有變更保全。
- 下一個最小任務：實際WPF操作驗收獨立／途中提示／重開、標準10→4→取消6→後續不成交與三語切換；工具不可用時明列待操作，不以STA測試取代。保留自動Start後通用新單限制，未新增退出練習語意。不修改MarketReplayLab、履歷或AgentSessionTracker，不提交／推送／切分支。

## 固定練習自動行情推進（2026-10-15，Type A）

- 監看2026-10-15T06:47:58.321Z已處理結果提示189/189完成回合；用量唯一可用primary剩餘98%。兩庫既有dirty保留，沿最新規則與紀錄小步實作。Expected Files／實際僅TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、本紀錄。唯讀trading_explorer實作前盤點、實作後複核無阻擋缺陷，主Agent唯一寫入。
- 僅Active PartialFillCancel練習：TryApplyReport成功的Accepted建立自動Start／Advance0意圖，真正Cancelled建立後續Advance1000意圖，不靠命令成功、不靠任務參數、不依情境是否採納該report。不新增第一筆gate，等待所有送單／取消pending解決才開始。開始後原有通用禁止新單仍有效：使用者逐筆等待第一筆接受後將已進入播放，只有開始前排入且接受的多筆一起播放，此操作影響已明確說明。
- 以既有永不inline的IUiDispatcher及交易generation排程，busy時保留意圖等待既有完成通知，不忙迴圈、不重入adapter。固定兩筆行情各自至多一個自動動作；多個取消回報合併為一次後續1000ms，並非每取消一單都加一秒。抽出私人AdvanceReplay(TimeSpan)共用原本正式回報／結果順序，沒有改使用者毫秒輸入。重開成功清五旗標與舊工作，失敗重開保留；Dispose丟棄排隊動作。自動Start／Advance失敗保留錯誤並不自動重試。
- RED：建置成功，186/193通過、7失敗，缺少自動Start／Advance與標準情境自動完成。最小接線後193/193，補非目標接受＋其他pending拒絕後可啟動測試，總194。測試涵蓋命令成功尚無接受不啟動、固定0/1000不改9999輸入、重複接受／取消只動作一次、兩種失敗、舊代次／Dispose，以及真CSV多單共用4量後任務成交2取消8仍NotCompleted。標準真CSV三種提示資格最終10／4／6／6／0、事件1/2/3與命令1/2皆維持；取消後自動處理後續tick才完成。
- 驗證：直接cmd.exe verify.cmd全Debug Solution及194/194通過；VS2019 MSBuild Release零警告零錯誤、VSTest完整Release194/194、exit0。git diff --check通過。沒有GUI操作，不宣稱完整練習畫面已驗收。唯讀複核建議日後補取消意圖早於Start的交錯直接測試，未發現實際缺陷。
- 下一個最小任務為三語練習入口／資格顯示／提示區分與操作說明（包含自動開始後不可新送單）；之後做真實GUI驗收。一般模式／其他情境仍手動；未修改Core、adapter、MarketReplayLab、履歷或AgentSessionTracker，未提交／推送／切分支。無新增阻塞，舊決策已解除不再提醒。

## 實際結果差異與重開提示（2026-10-15，Type A）

- 監看2026-10-15T06:41:58.226Z已處理通用送單186/186完成回合，不重做；唯一可用用量視窗primary剩餘99%。讀取規則、基線、計畫與最新紀錄，兩庫既有dirty保留。PRACTICE-TARGET-ORDER-001已解除、無新阻塞、無提醒計數。
- Expected Files／實際八檔：TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、TradingPractice.Wpf/MainWindow.xaml、TradingPractice.Wpf/Resources/Strings.en-US.xaml／Strings.zh-TW.xaml／Strings.ja-JP.xaml、TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、TradingPractice.Tests/LocalizationTests.cs、本紀錄。無新增檔案、套件或csproj調整。唯讀trading_explorer先確認通知鏈及過期教學回報風險；主Agent實作，不改Core、adapter或一般交易規則。
- PracticeOutcomeText為純投影，只於Active固定情境且未完成時顯示；以教學已保存回報／命令的ClientOrderId找已套用的Order，不跟隨SelectedOrder，也不把教學LastReport當最新交易快照。顯示實際成交／取消／算術未成交／有效剩餘並對照目標；不從數量差異推斷其他訂單搶量等原因。終態且不是正常等待後續行情，或replay完成仍未達條件時提示可重開；正常4／6／0等待後續tick不誤報。未有可關聯證據且資料結束時只說未驗證完成，不猜追蹤草稿。
- XAML新增一個繫結文字區，位於提示開關控制之外，正常結果回饋不消耗獨立資格；沿用Dispatcher通知鏈與中英日資源。練習Begin入口仍未接新畫面，不宣稱完整實機體驗已完成。重開清除、切換選取不變、過期報告不變與語言切換均以正式投影驗證。
- RED：新增property斷言後verify建置17個CS1061，原因是PracticeOutcomeText尚不存在。最小實作首次因缺少System.Linq匯入而建置失敗，檢查後補正（非產品行為RED）。GREEN：verify.cmd直接cmd.exe完整Debug 189/189；Release完整Solution零警告零錯誤，VSTest 189/189。擴充真CSV多單2／8／0與正常4／6／0測試，新增三語終態／Dispatcher／過期回報案例；預期為固定常數，無改低交易斷言。
- 尚未做GUI驗收。下一最小任務：固定情境自動推進（實際Accepted後開始並推進初始行情、等待使用者取消、實際Cancelled後處理後續行情），保留所有合法委託通用送單資格與偏離時不假造完成的規則。之後接完整練習三語入口與實機操作；本輪無提交／推送／切分支。

## 通用送單資格與情境判定分離（2026-10-15，Type A）

- 使用者明確接受：所有符合通用規則的委託在練習中亦可送出，不限定第一筆或任務參數；多單共用行情可影響結果，依實際回報判定完成，不保證每輪成交4取消6。此決策取代先前「不符任務禁止送出」規劃。PRACTICE-TARGET-ORDER-001解除、count=0；一次提醒tradingpractice-2已送達且停用，不再提醒。正式工具已更新原tradingpractice五分鐘監看，保留用量40%停止線及其他限制，未建立重複監看。
- 本輪窄範圍／Expected Files與實際：TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、本紀錄。先讀規則、基線、計畫與最新紀錄並檢查兩庫dirty；所有可用用量視窗僅primary，剩餘100%。唯讀trading_explorer先確認改點；主Agent唯一修改，沒有進入bounded batch、提交、推送或切分支。
- VM移除任務參數送單gate與專屬停用理由，保留一般Pending、已載入、未播放、未等待回報、代次及Dispose等限制。Core情境匹配／進度規則、adapter與一般模式不變。既有未使用資源key暫留避免擴大範圍；尚未新增結果偏離說明UI。
- 測試先改為新需求，真正RED為176/184、8失敗（四個參數差異、三語切換、排隊數量變更仍遭舊gate阻擋），建置成功。最初一次shell指令混用分號未執行verify，已檢查原因，改為單獨cmd入口，非產品失敗。最小實作後184/184；再加真CSV多單及排隊後通用狀態失效兩項回歸，186/186。人工預期：先送2再送任務10，共用第一筆4量，各成交2；任務取消8後後續無成交，NotCompleted，允許重開。原單筆10→4→取消6成功路徑仍通過。
- 驗證：直接cmd.exe verify.cmd完整Debug Solution與186/186測試通過；VS2019 MSBuild Release完整Solution零警告零錯誤，VSTest完整Release186/186。diff check與兩庫保全檢查於收尾核對；無GUI操作，不能稱新練習畫面已驗收。
- 下一個最小任務：補練習結果偏離的具體原因與重新開始提示，再接固定行情自動推進及三語畫面；不能以「第一筆才准送」恢復舊限制。情境目前仍追蹤原有匹配委託，但不限制其他合法交易；若未達目標保留未完成，不假造完成。尚無新的產品決策阻塞。

## 監看決策提醒（2026-10-15T04:54:56.531Z，Type D）

- PRACTICE-TARGET-ORDER-001仍未收到人類回覆；本次為詢問後第3個不同檢查，count=3、lastCheck=2026-10-15T04:54:56.531Z。可用primary剩餘91%，未開始新功能工作。已完成項目不重做；下一步仍須確認單一任務委託規則，再接自動推進及三語畫面。
- 正式automation工具已成功建立一次提醒tradingpractice-2，預定2026-10-15T04:59:22Z（臺北12:59:22），依設定時工具時間04:56:22Z加三分鐘。已讀回設定確認COUNT=1；目前為已排程，不宣稱已送達或有聲系統鬧鐘。此阻塞不得再建立提醒；收到回覆／解除時歸零並取消尚未送達提醒，提醒執行後停用自身。先前被工具拒絕的排程嘗試未建立提醒。
- Expected Files僅docs/LEARNING_LOG.md；無產品或測試修改，沒有GUI操作，不自行決定未授權產品規則。既有dirty保留，不提交／推送／切分支，不修改MarketReplayLab、履歷或AgentSessionTracker。
- 本輪直接cmd.exe執行verify.cmd：Debug完整Solution與184/184測試通過，FINAL PASS、exit0；本輪未重跑Release，不借用舊驗證宣稱新驗證。git diff --check完成後回報；無功能開發完成宣稱。

## 監看狀態（2026-10-15T04:49:56.452Z，Type D紀錄）

- 已處理固定行情準備184/184完成回合；沒有重複派工。primary用量剩餘92%。PRACTICE-TARGET-ORDER-001仍無人類回覆，本次為詢問後第2次不同檢查：count=2、lastCheck=2026-10-15T04:49:56.452Z、reminderId無。尚未達3次，不建立提醒；下一個不同檢查若仍無回覆，依當時時間安排三分鐘後一次提醒。自動推進仍待決策，無新增產品規則。
- 本次Expected Files僅本紀錄，沒有產品／測試修改或GUI操作，不重新開發已完成項目。執行verify.cmd與diff check核對記錄變更；原dirty保留，未提交／推送／切分支。MarketReplayLab未寫入。

## 固定練習行情自動準備（2026-10-15，Type A，完成本輪窄範圍）

- 監看tradingpractice檢查2026-10-15T04:44:56.378Z，已處理前輪單一任務委託決策紀錄。本輪只執行不受該決策影響的固定fixture準備，不進行自動Start／Advance或單一target gate。可用primary剩餘93%，未兌換額度；起始兩庫內容與前輪收尾一致，原有dirty保留。
- Expected Files／實際三檔：TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、本紀錄。沒有新檔案／csproj／套件／參考變更；固定Samples/partial-fill-cancel.csv沿用既有Content部署，沒有改檔案內容。先由唯讀trading_explorer確認接點，再由主Agent修改；完成後唯讀複核無阻擋問題。
- PartialFillCancel的Begin與Active Restart一律從AppDomain.BaseDirectory/Samples/partial-fill-cancel.csv載入，不依賴輸入的ReplayCsvPath，空白或任意輸入不阻擋Begin。成功才原子更新路徑顯示、新交易session、Attempt與訂單；失敗保留舊輸入與狀態。非Active Restart及其他情境仍使用使用者指定路徑，原本空白路徑gate不變。
- UpdateReplayInput捕捉交易generation，並檢查同步／交付中的重開guard；成功重開前排隊的舊path setter及集合重設通知重入不能覆蓋新來源顯示。Active時欄位仍可輸入，這是查詢輸入值而非不可變來源憑證；每次固定練習真正Load均忽略該值，成功後顯示實際path。未將顯示值宣稱永久可信metadata，畫面只讀化留後續UI接線。
- RED：先新增六個案例（DataRow），完整verify建置成功，179/183通過、4失敗，分別為空白path不能Begin（測試第27行）、任意path未改用sample（第30行）、兩種失敗保全流程實際仍讀自訂檔（第60行）。讀取失敗後最小修正，另加舊queued path／通知重入案例，總新增7項。真adapter實際載固定CSV並手動Start/Advance0，確認4@100；只準備行情並未自動播放。其他情境、一般重開、失敗保留與新generation隔離均通過。
- 最終直接cmd.exe verify.cmd：Debug/Any CPU完整Solution184/184、FINAL PASS、exit0；VS2019 MSBuild16.11.6 Release完整Solution零警告零錯誤，VSTest16.11.0＋既有MSTest2.1.2完整Release184/184、exit0；Debug同為零編譯警告錯誤。git diff --check通過。沿用SDK登錄探索所需且工具核准的一般使用者環境，沒有改安全設定、harness或斷言掩蓋錯誤。
- 保全：TP只有上述三檔與起始不同；兩庫master、HEAD、index與status列表保持不變。MRL168檔SHA-256、binary diff及status完全不變；未暫存、提交、推送、切分支，未改MarketReplayLab／履歷／AgentSessionTracker。沒有GUI驗收，不能稱新體驗已完成。
- blocker PRACTICE-TARGET-ORDER-001仍未收到人類回覆；本次是詢問後第1個無回覆檢查，count=1，lastCheck=2026-10-15T04:44:56.378Z，reminderId無。此檢查不得再次計數，未達3次不建立提醒。固定fixture小步完成不代表target決策已獲同意；下一步仍待確認「僅第一筆教學追蹤的正確草稿可送，送出前取消需完整重開」後，才接自動Accepted→Start/Advance0→取消→Advance1000。新三語畫面及實機驗收仍未完成；已完成Core資格／VM生命週期／參數限制／固定來源勿重做。

## 固定行情自動推進前置盤點：單一任務委託決策（2026-10-15，受阻；本輪僅Type D紀錄）

- 監看tradingpractice檢查2026-10-15T04:39:56.284Z，已處理前輪「練習限定送單」177/177完成結果，不重做。可用primary剩餘93%，其他視窗未提供，沒有額度兌換。讀適用AGENTS與最新紀錄；兩庫內容／Git狀態與前輪收尾一致。原預定Type A固定行情自動推進，唯讀trading_explorer發現未決產品邊界，未開始產品或測試修改。
- 具體證據：TutorialSession.ObserveDraft第一次匹配後即固定私有clientOrderId；第二筆正確草稿不再觀察。MainWindowViewModel.CanSendOfflineOrder只檢一般送單條件及任務參數，沒有主委託限制。因此同輪兩筆AAPL Buy100×10可在自動Start之前先後送入adapter，與固定單一委託的4單位tick共用成交量；不應依排程快慢假設只有一筆單。
- 待決策blocker ID：PRACTICE-TARGET-ORDER-001。建議固定練習只允許第一筆被教學實際追蹤的符合條件草稿送出，其他草稿可建立／取消但不可送；若追蹤草稿於送出前本機取消，須完整重開，不偷偷改追蹤第二筆。這會新增使用者可見的操作限制，故依「未決語意先詢問」停在此處，不自行把建議當既定規則。一般與其他情境不受影響。
- 本輪結尾向使用者首次詢問上述選擇。最近檢查2026-10-15T04:41:26Z；詢問後無回覆的後續檢查次數目前0，reminder ID無。此檢查不得重複計數。後續每次心跳先讀新回覆；若同一阻塞連續三次檢查仍未回覆，第三次用正式automation安排當時三分鐘後的一次提醒，每個阻塞只一次；未達門檻不設鬧鐘。收到回覆即歸零。監看尚未停用，不視為用量阻塞。
- 未受此決策影響的下一小任務可切為「固定fixture準備」：PartialFillCancel Begin／Restart改用輸出Samples/partial-fill-cancel.csv、忽略任意路徑，成功才原子重開；其他情境與一般模式不變。若使用者尚未回覆，下一檢查可只做此窄步，仍不實作有爭議的單一target gate或自動推進。後續三語新畫面需完成生命周期與target規則後再接；不把本阻塞當作其他安全工作全部不可做。
- Expected Files／實際僅docs/LEARNING_LOG.md。沒有產品／測試修改，無RED／GREEN功能宣稱。為保存交接基線，本輪直接cmd.exe verify.cmd Debug完整Solution177/177、FINAL PASS；VS2019 MSBuild Release全Solution零警告零錯誤，VSTest完整Release177/177、exit0。沒有GUI操作。兩庫git diff --check及原有變更保全檢查；不提交、暫存、推送、切分支，不修改MarketReplayLab、履歷或AgentSessionTracker。

## 練習限定送單與三語差異回饋（2026-10-15，Type A，完成本輪窄範圍）

- 監看tradingpractice檢查2026-10-15T04:32:26.174Z，已讀取並處理前輪「VM生命週期與提示接線」164/164完成結果，不重做。開工用量唯一可用primary剩餘95%（已用5%），未兌換額度。兩庫起始SHA-256與前輪收尾完全一致；遵守適用AGENTS及基線／計畫／最新紀錄，保留dirty。無外部阻塞，未回覆計數0、提醒ID無。
- Expected Files／實際八檔：TradingPractice.Core/Integration/TutorialScenarioDefinition.cs、TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、TradingPractice.Tests/LocalizationTests.cs、TradingPractice.Wpf/Resources/Strings.en-US.xaml／Strings.zh-TW.xaml／Strings.ja-JP.xaml、本紀錄。無新增檔案、套件、參考或csproj調整；不修改Order、validator、adapter、XAML、撮合或MarketReplayLab。
- 唯讀trading_explorer先確認接點、正式實作後複核無阻擋缺陷。Core將原有四欄匹配整理為GetDraftMismatch＋TutorialDraftMismatch flags；原MatchesDraft沿用同一結果，不改教學目標或驗證規則。Symbol仍Ordinal、Price/Quantity直接比較，未指定的欄位不限制；Core沒有翻譯文字。
- VM僅IsPracticeActive時加入任務gate，原有基本送單條件先檢查，Execute亦再次檢查。不符AAPL Buy100×10的合法草稿仍可建立、選取及本機取消；不呼叫environment、不耗命令序號、不假造Rejected回報。一般／僅教學模式與無固定參數情境不加限制。DisabledActionReasons使用同一差異結果與三語資源，逐欄列預期／目前值並提示取消草稿重建；既有忙碌、尚未載入、終態等前置原因優先，不用教學步驟替代正常回饋。
- RED先加行為測試。首次因MSTest2.1.2沒有StringAssert.DoesNotContain而出現CS0117，屬測試草稿API錯誤，不列產品RED；檢查後改為Assert.IsFalse(Contains)。真正RED：完整verify建置成功、168/176通過、8失敗；四欄不符仍CanExecute=true（測試第38行）、三語缺差異（第78行）、queued修改仍送出1筆（第132行）。為閱讀被截斷的訊息，另篩選新測試類別確認同8失敗，非盲目重跑。三語欄位標籤使用現有Column資源的完整名稱（商品代碼／方向／數量（股）等），測試常數同步實際既有術語，未改產品標籤。
- 最小實作GREEN176/176，再依複核補一個Core直接測試保護null／Ordinal大小寫／四差異組合與無副作用。新增總計13案例：四個單欄、三語多欄、一般與教學-only兩種、無固定條件兩情境、排隊後數量改變、Core比對。原164案例均保留，真CSV VM的10→4→取消6→後續不成交仍通過。
- 最終直接cmd.exe verify.cmd：Debug/Any CPU完整Solution、177/177、FINAL PASS、exit0。VS2019 MSBuild16.11.6 Release完整Solution與VSTest16.11.0＋既有MSTest2.1.2完整測試：177/177、exit0；兩種建置零警告零錯誤。沿用已核准一般使用者環境解決SDK登錄探索限制，不改ACL／harness。git diff --check通過；原Git LF→CRLF提示不是編譯警告。
- 保全：兩庫master、HEAD、index及status列表保持起始；TP原有tracked/untracked內容只上述八檔改變；MRL168檔SHA-256、binary diff與status完全不變。未提交、暫存、推送、切分支，未修改履歷或AgentSessionTracker。本輪沒有實機GUI驗收；新練習入口尚未接XAML，不能宣稱新體驗畫面完成。
- 目前任務已完成；下一個最小任務為固定行情自動準備／推進：只在練習模式成功啟動時使用固定fixture，實際Accepted後開始並推進0ms得到4，等使用者取消6，實際Cancelled後推進1000ms確認不再成交；注意命令結果／回報FIFO與generation隔離，不改一般模式。其後才接新三語畫面及實機驗收；Core資格、VM生命週期、練習送單限制不再重做。五分鐘監看維持，無新阻塞提醒。

## 練習生命週期與提示 VM 接線（2026-10-15，Type A，完成本輪窄範圍）

- 監看 tradingpractice 本次檢查 2026-10-15T04:22:26.004Z；已處理前輪「練習資格 Core 模型」完成紀錄，不重做。啟動前所有可用用量視窗只回傳 primary：已用3%、剩餘97%，高於40%停止線；無額度兌換。無外部阻塞，未回覆計數0、提醒ID無。現在完成的是VM生命週期，不是整體新練習UI；下一檢查不得重複派送本項。
- Expected Files／實際四檔：TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、新增TradingPractice.Tests/PracticeLifecycleViewModelTests.cs、TradingPractice.Tests/TradingPractice.Tests.csproj（一筆Compile）、本紀錄。保留所有dirty；不改Core模型／交易契約／adapter／XAML／三語資源或MarketReplayLab。先由唯讀trading_explorer確認接點；主Agent唯一寫入，未啟動批次或提交。
- BeginPracticeCommand明確啟動獨立於提示顯示的練習。實際LoadReplay成功後才與原有完整Restart共用原子重設，換交易generation、重新訂閱並私有建立新PracticeAttempt；失敗保留原訂單、資格與證據。完成後仍保留本輪結果，不自動切回一般模式。未Begin的既有一般／教學行為照舊；本輪沒有新增退出練習入口。
- IsPracticeActive、PracticeHasUsedHints、IsIndependentPracticeEligible、PracticeCompletion為唯讀投影；四種Observe路由轉交既有Core規則，不重算交易／教學判定。途中開提示不可逆失去獨立資格，關閉不恢復；完成後查閱提示不改歷史結果。完整成功Restart才以當下提示設定開始全新資格。Active時禁止切換scenario、教學-only reset或普通Load繞過完整重開。
- 提示setter捕捉Attempt reference與交易generation，排隊交付時再核對；重開同步通知中不能改提示／重入Begin。所有新增狀態與通知沿既有dispatcher，舊回報／舊排隊提示／Dispose後工作不影響新輪。普通Load停用的練習專用說明、啟動／退出按鈕與資格文字尚未接UI，留待三語畫面小任務，不宣稱目前畫面已可使用此新入口。
- 基線直接cmd.exe執行verify.cmd：157/157、FINAL PASS。RED先加測試及Compile，Debug MSBuild exit1、37個CS1061均為缺少BeginPracticeCommand與資格投影API（首個在新測試第29行），未改產品假造失敗。再最小接線，首次GREEN164/164，原有157案例保留。新增7案例（含3個DataRow）：真CSV引導／獨立／途中提示；成功完整重開與失敗保留；一般教學不是練習；代次／重入隔離；Dispatcher通知／Dispose。真CSV由VM命令走正式adapter，最終原始10、成交4、取消6、未成交6、有效0，取消後仍未完成，後續1000ms行情才完成；回報序號維持1/2/3。
- 唯讀複核無阻擋缺陷，依建議補Active且Orders為0時普通Load不呼叫environment的斷言，單獨保護新增gate。補強後重新verify.cmd：Debug/Any CPU完整Solution、164/164、FINAL PASS、exit0；VS2019 MSBuild16.11.6 Release完整Solution零警告零錯誤，VSTest16.11.0＋既有MSTest2.1.2完整Release164/164、exit0。Debug同樣零編譯警告錯誤。沿用已查明SDK登錄探索需一般使用者環境的工具核准，不改ACL／harness，沒有非預期失敗或盲目重試。
- 兩庫git diff --check通過（Git原有LF→CRLF提示不是編譯警告）；無新套件或參考。逐檔SHA-256確認本輪TP只上述四檔；MRL168個tracked/untracked非ignored檔案、status、binary diff、index、master及HEAD完全不變。兩庫原有dirty保留，未暫存、commit、push、切分支、修改履歷或AgentSessionTracker。
- 驗收清單：Core資格模型已驗收；VM生命週期／提示接線已通過自動測試；練習限定送單未實作（下一個最小任務：合法但不符AAPL Buy100×10的草稿可建立，Active時禁止送出並用三語指出差異，一般模式不變）；固定行情自動準備／推進未實作；新三語練習畫面／實機操作待後續。此輪無GUI操作，不能以164項測試代替新體驗實機驗收。既有五分鐘監看維持，不重啟已完成的舊履歷範圍。

## 練習資格 Core 模型（2026-10-15，Type A，完成本輪窄範圍）

- 本輪承接使用者確認的引導／獨立練習決策，只實作第一個小任務：練習資格與完成分類，不接VM、XAML、送單限制或自動推進。先讀適用規則、基線、計畫及最新紀錄；可用額度剩餘99%，未兌換。唯讀trading_explorer於實作前確認接點、實作後複核無阻擋問題。
- Expected Files／實際範圍共五檔：新增TradingPractice.Core/Integration/PracticeAttempt.cs、TradingPractice.Tests/PracticeAttemptTests.cs，修改Core/Tests傳統csproj各一筆Compile，以及本紀錄。既有未提交工作保留；不改TutorialSession、Order、adapter、ViewModel、畫面、三語資源或MarketReplayLab。
- PracticeAttempt私有建立全新TutorialSession，公開唯讀Definition/Generation/Progress及提示／資格欄位。提示曾開啟即HasUsedHints=true，關閉仍不恢復IsIndependentEligible；四個Observe方法只轉送現有證據規則，不重寫交易或教學判定。CompletionKind為NotCompleted/Guided/Independent，只有正式Progress.IsCompleted才完成。沒有接受外部舊session/progress或直接指定完成的入口，也沒有Reset/Restart；新一輪使用新實例。
- 已完成Attempt視為closed，後續提示／回報／命令／Advance均不修改結果或證據。使用者決定的是「途中」使用提示會改為引導，因此完成後查閱說明不追溯改成績；後續UI可自行呈現完成後說明，不拿此模型的提示開關改寫已完成紀錄。新Attempt本身不會重載市場，未來VM必須在成功建立新交易工作階段後才更換Attempt，並於排隊時捕捉Generation；不宣稱能辨識被呼叫端錯誤換上新generation的舊事件。
- 基線首次verify在SDK探索失敗：Microsoft.Common.CurrentVersion.targets:94／MSB4184，ToolLocationHelper.GetPlatformSDKLocation(Windows,7.0)登錄權限不足，3個專案未進入編譯，Tests skipped。檢查建置targets與登錄讀取後，經工具核准在一般使用者環境執行原verify，基線148/148 FINAL PASS。不改ACL、登錄、安全設定或harness，沒有盲目重試相同環境。
- RED：先新增測試與Tests Compile，正式模型尚未實作；Debug MSBuild exit1，4個CS0246/CS0103指向PracticeCompletionKind缺少（Tests第49～53行），確認為預期缺口。再新增最小Core模型與Compile，未調低斷言。
- GREEN新增9個案例（含DataRow）：初始兩種資格、提示開關不推進／不可逆、真CSV三種提示歷史、命令成功／拒絕／未套用報告不算完成、不同代次的全部入口、新實例獨立與舊結果保留、null／不符草稿不變及無可變session外洩。真實Samples/partial-fill-cancel.csv→正式adapter→Order.TryApplyReport→TutorialSession：Accepted/Fill/Cancelled序號1/2/3；取消後仍NotCompleted，後續1000ms行情才完成；三組最終固定10/4/取消6/未6/有效0，沒有用待測邏輯計算預期。
- 最新verify.cmd直接cmd.exe：Debug/Any CPU全Solution、157/157、FINAL PASS、exit0；VS2019 MSBuild Release全Solution與VSTest16.11+既有MSTest2.1.2 adapter：157/157、exit0。Debug/Release建置均零警告零錯誤。原有148個案例全保留，沒有新套件、參考或framework變更。git diff --check通過，新檔及本紀錄無行尾空白。
- 保全：兩庫master、HEAD/index不變；逐檔SHA-256核對TP只有上述五檔差異（新檔2、既有檔3），其餘原有tracked/untracked非ignored檔案不變。MRL全部168檔、status、binary diff及index完全不變。沒有暫存、提交、推送、切分支、修改履歷／AgentSessionTracker或監看。
- 本輪Core功能與測試完成，但新練習體驗尚未接UI，沒有GUI驗收宣稱。下一個最小任務：在VM的練習生命週期與提示開關接入PracticeAttempt，保留一般模式及既有交易規則，以fake dispatcher驗證新交易session／舊通知隔離。送單任務限制與自動推進仍為後續獨立小任務，不能將本輪157項通過稱為整體新設計完成。

## 履歷功能最終總驗收（2026-10-12 03:49～03:50，Type D，完成）

- 本輪只做最終驗證與文件對照，不擴功能、不重做已驗收教學。Expected Files：本紀錄、MarketReplayLab/LEARNING_LOG.md、MarketReplayLab/RESUME_ACCEPTANCE.md。讀取規則、最新紀錄及唯讀履歷／指南；保留全部dirty，沒有修改產品、測試、履歷或AgentSessionTracker。
- 最新實跑：直接cmd.exe執行verify.cmd，Debug/Any CPU 148/148、FINAL PASS、exit0；VS2019 MSBuild 16.11.6 Release全Solution，零警告零錯誤，VSTest 16.11.0搭配原MSTest.TestAdapter.2.1.2，148/148、exit0。另直接Debug摘要建置確認零警告零錯誤；未變更harness。MRL scripts/verify.cmd Debug及scripts/test.cmd Release各592/592、零編譯警告錯誤、exit0；既有ZIP原子覆寫測試沿工具核准的一般使用者權限，未變更ACL或斷言。不是引用前輪測試數。
- 本輪基線與MRL-09收尾逐檔比對：TP所有77個tracked/untracked非ignored檔案完全一致；MRL168檔僅其學習紀錄的前輪收尾文字不同，產品/測試/樣本/專案檔均一致。因此沿用既有真Release GUI證據，不冒稱本輪重新操作GUI：TP三情境01a12c55-216c-74b2-a5d9-7317943ffe63、模式切換01a12c30-43de-7293-860c-b141e5e64103、完整重開01a12c4b-b713-7333-9329-c5d583c00b8b；MRL播放重現01a12c6c-1fb1-7562-9ba7-7f22c62260a6、圖表對照01a12c75-9125-7742-8778-72e72b046cd8。
- TP-01～07、MRL-01～09及BOTH-01～02皆核對完成。三種教學由真實驗證/已套用回報推進、關閉仍追蹤、三語保留狀態、重開隔離舊通知；實際10/4/取消6/未成交6/有效0及後續無成交已有GUI與本輪測試。MRL tick量共用、下一Bar開盤／最後訊號不虛構成交、成本與故障語意、1000→997淨-3逐步常數均在本輪全套中通過。
- 最終履歷四個條列及本次授權教學補充的「敘述→實作→測試／實機證據」表位於D:/Code/MarketReplayLab/RESUME_ACCEPTANCE.md；唯讀履歷與指南未改。產品限制仍為離線練習／既定模擬模型，不保證實盤績效；TP僅播放前送单，MRL Orders無選取定位、決策Evidence未納入ZIP，均不是本次必要新增範圍。
- 目前任務／下一步：無，停止監看；無外部阻塞、提醒計數0。本輪不操作automation，不宣稱已停用；由監看端讀取此完成結果後停用，不再派送功能。
- 收尾保全：兩庫master與HEAD/index/status保持起始不變，原有未提交變更保留；本輪只更新上述三份文件，沒有刪除或新增產品檔，兩庫git diff --check及文件空白檢查通過。未暫存、提交、推送、切分支或合併儲存庫。

## 三情境新session驗收與行情欄頭三語（2026-10-12，Type A，完成）

- 已處理完整重開回合01a12c4b-b713-7333-9329-c5d583c00b8b；本輪用量剩餘72%，dirty保留，不重做既有重開/交易規則。
- Expected Files：Wpf/MainWindow.xaml、Tests/LocalizationTests.cs、Tests/TradingPractice.Tests.csproj、本紀錄、MRL/RESUME_ACCEPTANCE.md（前兩專案前綴TradingPractice.）。唯讀Explorer確認五個翻譯key三語已存在，無須改資源；測試使用.NET內建WPF參考及部署實際XAML，沒有新套件/產品參考。三情境分別zh-TW/en-US/ja-JP，各先完整重開。
- 最小修正：模擬行情Symbol/LastPrice/Change/ChangePercent/UpdatedAt五欄沿用委託表的Header/TextBlock DynamicResource，讓資源查找與變更由視覺樹傳遞；數值Binding/StringFormat/Width完全保留，沒有增加不存在的行情數量欄。不改VM/code-behind/Core/adapter或三語既有文字。
- 新測試ActualMarketHeaderPresentation_ChangesLanguagesWithoutReplacingQuotes讀取正式XAML部署副本中的行情DataGrid，於STA建立離屏實際視覺樹；同一grid依en→zh→ja→en更换資源，逐欄人工常數斷言實體ColumnHeader文字與同一行情集合/價格。它驗證局部呈現，不假冒完整App語言切換；完整App另以GUI驗證。首次測試草稿誤用MarketQuote setter造成3個編譯錯誤，讀正式constructor修正後才得到真正RED：147/148，Expected Symbol／Actual空字串（沒有Application全域資源的離屏host，舊column無法找到host資源）。正式XAML修復後相同測試GREEN，未改預期。
- 驗證：直接cmd.exe執行verify.cmd，Debug/Any CPU 148/148、FINAL PASS、exit0；VS2019 MSBuild Release全solution零警告零錯誤；VSTest Release+既有MSTest2.1.2，148/148、exit0。Tests只明列系統WPF framework references，無新第三方套件。
- Release GUI（03:02起，本回合Computer Use截圖及accessibility tree）：情境一zh-TW，選有效草稿後完整重開，Loaded/空Orders/0/1。AAPL價格0數量0按新增觸發真實validator「委託價格必須大於零」，仍空Orders/0/1；修正100×10後Pending TP-1、1/1、舊錯誤清除、結果明示草稿不等於核心接受。五個行情欄頭中文，固定目標/結果/錯誤/下一步及停用原因可讀。
- 情境二en-US：切語言保留第一情境Pending/1/1；選Submit後完整重開確認空Orders/0/2，建立AAPL100×10到1/2，再選取送出收到真實Accepted回報1、Submitted、有効10、2/2。送出停用且具體原因可見，五個行情欄頭英文。GUI不捏造Rejected；拒絕與命令成功不等同Accepted由同輪綠燈TeachingViewModelTests.CommandSuccessWaitsForAppliedAcceptance_AndRejectionDoesNotComplete、OfflineTradingViewModelTests.RejectedReport_IsAppliedBeforeRejectedCommandCompletion等覆蓋。
- 情境三ja-JP：切語言保留第二情境Submitted/2/2，選Partial後完整重開確認空Orders/0/5。新TP-1→Accepted1/2步→Start→Advance0：Fill2、4/未6/有效6、3/5→Cancel：回報3、取消6/未6/有效0、4/5→Advance1000：處理1筆後續行情、Completed、01:30:01、5/5，無新增回報，最終原始10/成交4/取消6/未成交6/有效0。日文五欄與固定教學區同步；長停用原因可捲動，不遮交易按鈕。模擬行情值與03:02:29時間在三語切換中保持不變。正常關閉驗收視窗，沒有網路或真實交易。
- 本輪只完成TP必要缺口。下一個最小動作只針對MRL驗收表仍待驗證的MRL-01/05/09及兩庫最終證據一致性，不重做已完成TP教學，不修改履歷。
- 收尾：唯讀Explorer審查未見阻擋缺陷，確認局部呈現測試/實際GUI的證據界線。兩庫master、HEAD、index、status保持本輪起始一致；檔案SHA-256比對TP僅Expected Files四檔，MRL僅RESUME_ACCEPTANCE，其餘全部tracked/untracked非ignored檔案及MRL tracked diff不變，無刪除。兩庫git diff --check exit0。沒有提交、推送、切分支或修改履歷/AgentSessionTracker；MRL本輪未重跑產品測試。

## 完整練習重開（2026-10-12，Type A，完成本輪窄範圍）

- 接續已驗收回合01a12c30-43de-7293-860c-b141e5e64103，三語固定區137/137不重做。讀兩庫規則、唯讀履歷與指南4.6、最新契約/adapter/VM；用量剩餘76%，保留dirty master。
- Expected Files：TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs、MainWindow.xaml、Resources/Strings.en-US.xaml、Strings.zh-TW.xaml、Strings.ja-JP.xaml；新增TradingPractice.Tests/PracticeRestartTests.cs、Tests csproj、LocalizationTests.cs；本紀錄；MRL僅RESUME_ACCEPTANCE.md。Core/adapter/MRL產品不改。
- 唯讀Explorer確認LoadReplay已先完成I/O才替換，失敗不替換session。加入獨立交易generation守護排隊命令/report/result/Advance；教學generation仍獨立。成功才commit完整新狀態；失敗以獨立重開錯誤欄呈現，不清原Status/ReplayError/教學。下一步三情境各自全新session實機驗收＋舊行情欄頭多語。
- 接續處理回合01a12c3e-a96c-7a83-9b61-a03131eef951：該回合147項已通過但GUI收尾未完成；本輪不重做既有功能。使用者門檻為剩餘低於40%，監看續作時確認74%。
- RED/GREEN：新增契約入口測試先因CS1061失敗；初版144/144。補通知再入案例先144/147，修正新草稿繼承舊教學代次及新增狀態資源後147/147。唯讀Explorer再發現重開CollectionChanged通知內設定推進毫秒數可排入新代次；強化既有真實adapter測試後146/147，單測確認Expected 0／Actual 1000（PracticeRestartTests AssertFresh）。setter加入與其他輸入一致的commit guard，完整147/147恢復，未降低斷言。
- 測試涵蓋：真實CSV部分成交後完整重開並再走10/4/取消6；失敗保留舊pending cancel及證據；舊捕捉delegate、排隊Accepted、命令結果/取消拒絕/例外與Advance成功/失敗不污染新TP-1；舊推進輸入、雙擊、通知再入、Dispose、真實載入失敗。CommandSequence與EventSequence均於新session重新從1開始，彼此獨立。
- 最終驗證：直接cmd.exe `.\verify.cmd` Debug/Any CPU，147/147、FINAL PASS、exit0。VS2019 MSBuild Release全方案（/m:1 /nr:false /p:UseSharedCompilation=false）零警告零錯誤；VSTest Release配既有MSTest2.1.2，147/147、exit0。沒有新增套件、Core契約或adapter修改。
- 實際GUI：02:50起以Computer Use操作本輪Release。英文教學模式選Buy10/fill4/cancel6；真實sample載入、AAPL Buy100×10→Accepted回報1、2/5→Start、Advance0→PartiallyFilled回報2、成交4/未成交6/有效6、3/5。按完整重開後Orders空、輸入空/0、Loaded勾選、Started/Completed未勾、虛擬時間空、0/5且無舊結果；語言/模式/情境/CSV保留。新草稿再次TP-1，送出後Submitted、回報1、成交0/未成交10/有效10、2/5。證據為本回合工具截圖及accessibility tree；generation與舊排隊通知由自動化測試觀察，不宣稱GUI可直接看見token。驗證視窗已正常關閉。
- 保留限制：本輪只完成完整重開；三情境各自新session的完整GUI與舊模擬行情欄頭多語仍下一小任務。依既有同步dispatcher/environment契約，不加入並行、網路或背景工作；載入失敗不換代。沒有提交、推送或切分支。
- 收尾保全：兩庫master/HEAD/index不變；對本任務起始SHA-256清單，TP僅Expected Files九檔改動（含新增測試），MRL僅未追蹤RESUME_ACCEPTANCE改動，其餘tracked/untracked非ignored檔案全部一致，MRL tracked diff完全不變。TP status展開非ignored項目30→31，MRL117不變，無刪除。兩庫git diff --check exit0；新測試行尾空白搜尋無符合（rg exit1表示無符合）。MRL本輪未重跑產品測試，不借用舊結果宣稱新驗證。

## 三語固定教學呈現（2026-10-12，Type A，完成本輪窄範圍）

- 範圍：沿用既有教學 observer，只增加模式／情境／進度重設、目標／結果／錯誤／下一步與不可用原因；不改交易規則。唯讀 Explorer 已完成，保留兩庫 dirty master。
- Expected Files：Wpf/MainWindow.xaml、Wpf/ViewModels/MainWindowViewModel.cs、Wpf/Resources/Strings.en-US.xaml、Strings.zh-TW.xaml、Strings.ja-JP.xaml；Tests/TeachingViewModelTests.cs、Tests/LocalizationTests.cs；本紀錄；MarketReplayLab/RESUME_ACCEPTANCE.md。前述 Wpf／Tests 均為 TradingPractice.Wpf／TradingPractice.Tests。不新增套件或專案參考。
- 接續 VM 完成回合 01a12c1e-3198-7c40-84e6-24ecb4ccd469（131項）；01a12c27-a8eb-7020-9329-76c32666419c 僅回覆門檻，沒有實作本UI任務。下一個小任務仍為完整練習重開語意＋三情境實機驗收。
- 最小實作：右側獨立可捲動教學欄保留原交易版面；模式開關只控制固定四區塊的 Visibility，情境與進度重設及停用原因仍可操作／閱讀。47個新key三語完整，情境以穩定ID映射DynamicResource；資料與教學完成判定均未改。新字串只由真實Progress／validator／parser結果投影，命令成功明示仍待回報，Cancelled未成交6與有效0分開。最新成功回報會清除舊命令拒絕診斷，不比較command/event兩種序號；輸入診斷亦遵守generation，restart前排隊錯誤不污染新教學。
- RED：先新增呈現測試，verify build exit1，CS1061證明新呈現屬性尚不存在；同輪發現MSTest2.1.2不支援StringAssert.DoesNotContain，改用等價Assert.IsFalse/Contains。首次實作後134/136，原因為測試預期文字與既有資源不符，以及新通知打破既有Symbol最後通知斷言。讀取原資源後以明確原文字修正預期；產品改成僅停用原因確實變化才通知，保留舊Symbol測試、不降低斷言。另加取消拒絕→有效Fill清除錯誤及過期parser診斷隔離回歸。
- 最終驗證：直接cmd.exe執行 `.\verify.cmd`，Debug／Any CPU 137/137、FINAL PASS、exit0；VS2019 MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release /p:Platform="Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`，零警告零錯誤；VSTest Release DLL＋既有MSTest2.1.2 adapter 137/137、exit0。新增6個測試案例（含三語DataRows）；完整資源key集合測試同步擴充，未新增檔案／csproj／參考／套件。
- 實際GUI：2026-10-12 02:24起，以Computer Use操作Release視窗14093138，證據為本回合工具截圖與accessibility tree。英文選PartialFillCancel→載入真實sample→AAPL Buy100×10草稿1/5→送出Accepted2/5；切中文仍2/5→關教學→Start與Advance0→部分成交4→重開教學3/5。切日文保留3/5、Order選取與虛擬時間；取消後4/5、回報#3／4/6/6/0；Advance1000後5/5、01:30:01、Completed，原始10／成交4／取消6／未成交6／有效0。重設後教學0/5、交易數值與Completed不變；切送單情境0/2仍不清交易。原生视窗已正常關閉。沒有網路或實盤操作，不以VM測試代替上述GUI。
- 保全：TP只改Expected Files中的八檔，MRL只改RESUME_ACCEPTANCE；兩庫HEAD／master／status／index不變，原dirty工作保留。MRL除清單外全部tracked/untracked非ignored檔案SHA-256及tracked diff不變；兩庫git diff --check通過，無提交／推送／切分支。本輪未重跑MRL產品測試。
- 限制／下一步：本輪Reset只是教學進度重設，不是完整練習重開。三情境完整實機驗收與新環境／舊通知隔離留下一個小任務；GUI另确认既有模擬行情DataGrid欄頭在中日模式仍為英文，記入TP-05獨立缺口。本輪沒有擴大修改該舊功能或宣稱教學整體完成。環境例外沿原StatusMessage／ReplayError呈現，不捏造Core驗證結果。

## Day 1：唯讀基線盤點

### 已驗證

- 完整 Solution 的 Debug／Any CPU Build 成功，MSBuild 結束碼 0。
- 4 個 MSTest 測試全部通過，VSTest 結束碼 0。
- 測試目前只涵蓋 OrderValidator：合法請求、空字串商品代碼、零價格、零數量。
- 三個專案均為 .NET Framework 4.8；Wpf 與 Tests 各自參考 Core。

### 已知缺口

- GetValidationMessage 缺少價格與數量的正數錯誤訊息。
- 尚無實際下單、儲存與狀態流轉。
- 存在 TODO，其中部分已過時；純空白商品代碼的測試尚未完成。
- MainWindow.xaml.cs 存在未使用的 _orders。

## Day 1-1：Git 安全基線與 AI 學習 Harness

### 目標與變更

- 確認 Git 2.55.0.windows.5 可使用，執行 git init。
- 新增 .gitignore：排除 Visual Studio 個人設定、bin／obj、測試輸出及 packages，保留 packages.config 與專案原始碼。
- 新增 AGENTS.md：定義繁體中文、單一小任務、核心邏輯由學習者優先嘗試、適用時 TDD、建置測試與 diff 講解規則。
- 新增 PROJECT_BASELINE.md、LEARNING_PLAN.md、本紀錄。
- 未執行 git add 或 git commit；尚無首次提交，等待學習者審查。

### 本次驗證

- 完整 Solution Debug／Any CPU 建置成功，結束碼 0，輸出未見警告或錯誤。
- 全部 4 個測試通過，結束碼 0；使用本機套件，未執行還原或連網。
- git check-ignore -v 確認 .vs、bin、obj、TestResults、*.user、*.suo、packages 的代表路徑均符合忽略規則。
- 25 個原有檔案的 SHA-256 比對全部一致，未修改原始碼或既有設定檔。
- git ls-files --cached 輸出為空，沒有已暫存檔案。

### 下一步

先由學習者審查新增文件與 Git 狀態，再另行授權建立首次提交。後續以驗證錯誤訊息或單一邊界測試為最小學習任務，不在本次修改功能。

### 三題面試練習

1. git init、git add、git commit 各自做了什麼？為什麼只有 init 還不能回復到一個提交版本？
2. 為什麼應忽略 bin、obj、packages，卻保留 packages.config？
3. TDD 的紅燈、綠燈、重構各自確認什麼？新測試一開始就通過代表什麼？

## Day 1-2：完成已驗證的 Batch Harness 基線（2026-09-10）

### 目標與變更

- 建立唯一正式驗證入口 `verify.cmd`：獨立 Windows Batch，直接執行 VS2019 Professional MSBuild 與 VSTest；Build 失敗即跳過 Tests，保留工具結束碼。
- 使用 Debug／Any CPU、`/m:1`、`/nr:false`、`/p:UseSharedCompilation=false`，並在 setlocal 範圍設定 `MSBUILDDISABLENODEREUSE=1`。
- 使用既有 MSTest.TestAdapter 2.1.2；檢查工具、Solution、adapter 與 Build 後的測試 DLL。
- 已刪除未提交的失敗實驗 `scripts/verify.ps1`；AGENTS.md 已改為 Batch 驗證規則，保留驗證失敗不得 commit、不得自動重試與不得自動 push。
- 暫不記錄 console output，不使用 PowerShell、程序包裝、輸出重新導向或 timeout；既有實驗紀錄由 `.gitignore` 的 `/artifacts/logs/` 排除。
- 本次收尾只更新本學習紀錄，未修改業務程式碼；依使用者明確授權建立初始基線提交，訊息為 `chore: establish verified project baseline`。

### 驗證結果

- 外部驗證（使用者回報）：一般 PowerShell 執行 `.\verify.cmd`，BUILD PASS、4/4 Tests PASS、FINAL PASS，exit code 0。
- Codex 內部驗證（本次實際執行一次）：`whoami` 為 `<host>\<user>`；使用者回報 Repository ACL 已修復、改用 Windows unelevated sandbox。
- MSBuild 16.11.6：完整 Solution Debug／Any CPU Build 成功，0 warnings、0 errors，建置耗時 2.91 秒；既有輸出為最新，部分編譯目標依增量建置略過，非 Rebuild。
- VSTest 16.11.0、MSTest adapter 2.1.2：4/4 測試通過，測試回合約 0.9971 秒；FINAL PASS、程序 exit code 0，工具回報整次約 5.68 秒。
- 未重試、未新增套件、未設定 remote、未 push。
- `git diff --check` 無輸出、結束碼 0；完整初始暫存內容的 `git diff --cached --check` 發現既有程式與資源檔行尾空白，保留原始檔案並列為已知格式缺口，不宣稱此檢查通過。
- Git 暫存曾因 `.git/index.lock` 權限被拒絕，經提升操作權限核准後成功；不影響上述一般執行環境中的 Build／Test 成功結果。

### 已知缺口與下一個最小任務

- 尚未驗證 Release、其他平台或 GUI；測試只涵蓋現有四個 OrderValidator 情境。
- 過去 PowerShell Harness 在外部也曾卡住；精確根因未證實，不能歸因為已確認的 pipe deadlock。現行 Batch 入口已有外部與內部通過證據。
- 下一個最小任務：由學習者補上純空白商品代碼的回歸測試並說明 Arrange／Act／Assert；既有 IsNullOrWhiteSpace 可能使測試直接通過，不宣稱完成 TDD 紅燈階段。

### 三題面試練習

1. 為什麼 Batch 必須在工具結束後立即保存 `%ERRORLEVEL%`？
2. Build 成功與 Tests 通過各自提供什麼保證？增量 Build 與 Rebuild 有何不同？
3. 初始 commit 保存什麼？為什麼 bin、obj、packages 與實驗 logs 不應納入？

## Day 1-3：純空白 Symbol 回歸測試（2026-09-10）

- 需求：Symbol 為 null、空字串或純空白時回傳 SymbolRequired；本次只新增純空白案例，其他欄位使用合法值。
- 修改：在 OrderValidatorTests 新增 `Validate_WhitespaceOnlySymbol_ReturnsSymbolRequired`，使用 `CreateValidRequest()`，將 Symbol 設為三個空白字元，再比對 SymbolRequired。
- 起始驗證：執行一次 `.\verify.cmd`，Debug／Any CPU，MSBuild 16.11.6、VSTest 16.11.0、MSTest 2.1.2；Build 0 warnings、0 errors，原有 4/4 Tests 通過，FINAL PASS、exit code 0。
- RED 結果：未建立。現有 OrderValidator 已使用 `string.IsNullOrWhiteSpace(request.Symbol)`，新增測試第一次執行即通過，不是目前驗證邏輯不足。
- 最小正式修正：無；依使用者「測試意外通過就停止」的條件，不修改正式程式碼、不製造失敗、不建立 fix commit。
- 新增後驗證：再次執行 `.\verify.cmd`，同組態及工具；Build 0 warnings、0 errors（4.14 秒），原有四題與新增一題共 5/5 Tests 通過（測試回合約 0.7815 秒），FINAL PASS、exit code 0。這是直接通過的回歸驗證，不能宣稱 RED→GREEN 循環。
- 已知缺口：null Symbol 尚無獨立測試；空字串已有既有測試。現有程式能處理三種情況，但本次執行證據只涵蓋五個已存在的測試情境。
- 下一個最小任務：先確認這次以回歸測試提交的方向，再選擇一個尚未實作且可觀察的需求進行真正的 TDD。
- 面試練習：IsNullOrEmpty 與 IsNullOrWhiteSpace 有何差別？AAA 各負責什麼？新測試第一次就通過時，為什麼不能宣稱完成 RED→GREEN？

### 回歸測試提交確認

- 使用者確認此變更屬於既有行為的回歸測試，另行授權提交 `test: cover whitespace-only order symbols`；正式程式碼未修改。
- 提交前僅執行一次 `.\verify.cmd`：Debug／Any CPU，MSBuild 16.11.6、VSTest 16.11.0、MSTest 2.1.2；BUILD PASS（0 warnings、0 errors，1.18 秒）、5/5 Tests PASS、FINAL PASS、exit code 0。
- 提交範圍為測試檔與本紀錄；測試檔另補上檔尾換行，沒有建置產物。提交後僅做下一個需求候選的唯讀分析，等待學習者選擇，不自行實作。

## Day 1-4：拒絕未允許的 OrderSide，RED → GREEN（2026-09-10）

- 需求：只允許 OrderSide.Buy 與 OrderSide.Sell；其他數值回傳 SideInvalid。
- 三階段各執行一次 `.\verify.cmd`，使用 VS2019 MSBuild 16.11.6、VSTest 16.11.0、MSTest 2.1.2，完整 Solution Debug／Any CPU；三次 Build 均為 0 warnings、0 errors。
- Baseline：BUILD PASS、5/5 Tests PASS、FINAL PASS、exit 0。
- RED 契約：將 SideInvalid 加在 OrderValidationError 尾端，保留既有列舉數值；新增 `Validate_UndefinedSide_ReturnsSideInvalid`，Side 為 `(OrderSide)999`，Symbol 為 2330、Price 為 100m、Quantity 為 1000。此階段未修改 OrderValidator。
- RED 證據：Build 成功（10.08 秒），只有新增測試失敗，原有 5 題通過；實際訊息為「Assert.AreEqual 失敗。 預期: <SideInvalid>。實際: <None>。」；FINAL FAIL、exit 1。失敗直接來自缺少 Side 驗證，非編譯或環境錯誤。
- GREEN 最小修改：在既有 Symbol、Price、Quantity 檢查後加入 `request.Side != OrderSide.Buy && request.Side != OrderSide.Sell`，成立時回傳 SideInvalid，保留既有錯誤優先順序。
- 選擇明確比較：規格只允許 Buy／Sell；未來 enum 新增成員也不自動放行。非泛型 Enum.IsDefined 可在 .NET Framework 4.8 使用，但只回答值是否已定義，不完全等同於允許清單；未使用新版泛型 API。
- GREEN 證據：BUILD PASS（9.81 秒）、6/6 Tests PASS（測試回合約 0.3683 秒）、FINAL PASS、exit 0。無需額外重構。
- 修改僅含錯誤契約、驗證器、單一新測試與本紀錄；契約及驗證器另補上檔尾換行。無套件或架構變動，依授權提交 `fix: reject undefined order sides`，不設定 remote、不 push。
- 已知缺口：尚未獨立測試 Sell、負值 Side 與多欄位同時無效；WPF 的錯誤訊息 switch 尚未提供 SideInvalid 專屬文字，本次依範圍未修改 UI。
- 下一個最小任務：由學習者先說明 Buy／Sell 允許條件，再考慮補上 Sell 的合法案例作為回歸測試。
- 面試練習：為什麼 enum 變數可持有 999？Enum.IsDefined 與允許清單有何差別？為何「不是 Buy 且不是 Sell」使用 && 而不是 ||？

## Day 1-5：開發優先流程與明確的驗證錯誤訊息（2026-09-10）

- 第一階段僅修改 AGENTS.md，移除固定問答及等待學習者嘗試的流程，保留 TDD、驗證、diff、紀錄與提交閘門；獨立提交 `docs: switch to development-first workflow`（d7e9683）。依本次限定範圍，第一階段沒有修改其他檔案。
- 選定任務來自 LEARNING_PLAN 的 GetValidationMessage 缺口：非正價格、非正數量已有 Core 拒絕規則，但 ViewModel 缺少對應訊息而顯示未知錯誤。本次補齊這兩個分支，不新增業務規則。
- 在本次明確授權全自動完成 TDD 的範圍內，Tests 新增 Wpf 專案參考，以公開 SubmitCommand 與 StatusMessage 測試實際 ViewModel 行為；執行前已說明必要性。Core 未新增依賴，不新增套件，不建立視窗。
- 新增 MainWindowViewModelTests：零價格顯示「狀態：委託價格必須大於零」；零股數顯示「狀態：委託股數必須大於零」。兩題均確認命令可執行，執行後訊息正確且未新增訂單。
- Baseline／RED／GREEN 各執行一次 `.\verify.cmd`：完整 Solution Debug／Any CPU，MSBuild 16.11.6、VSTest 16.11.0、MSTest 2.1.2，三次 Build 均 0 warnings、0 errors。
- Baseline：8/8 通過、FINAL PASS、exit 0。`8eae922` 的 parent `6d61110` 已包含 8 個測試。
- RED：Build 成功（4.68 秒），原有 6 題通過，新兩題失敗。價格案例：「Assert.AreEqual 失敗。 預期: <狀態：委託價格必須大於零>。實際: <狀態：發生未知的驗證錯誤>。」股數案例預期「狀態：委託股數必須大於零」，實際相同未知錯誤；FINAL FAIL、exit 1。
- GREEN：僅以兩個 case 取代既有 TODO；BUILD PASS（7.18 秒）、8/8 Tests PASS、FINAL PASS、exit 0。沒有重構無關程式碼。
- 已知限制：本次為不建立 UI 的 ViewModel 測試，尚未驗證視窗 Binding 或 GUI；SideInvalid 專屬訊息仍未完成。下一個最小任務可補齊該既有錯誤的顯示分支。
- 提交僅含 ViewModel、測試檔、測試專案參考與本紀錄；不納入建置產物，不設定 remote、不 push。

## Day 1-6：SideInvalid 的 ViewModel 訊息（2026-09-10）

- 需求：ViewModel 遇到 Core 回傳的 `SideInvalid` 時，顯示明確的「狀態：買賣方向不合法」，並拒絕建立訂單。
- Baseline：執行 `.\verify.cmd`，Debug／Any CPU；Build 0 warnings、0 errors，6/6 Tests PASS、FINAL PASS、exit 0。
- RED：新增 `SubmitCommand_UndefinedSide_ShowsSideInvalidMessage`，以 `(OrderSide)999`、合法 Symbol／Price／Quantity 執行命令；Build 成功，原有 8 題通過，新測試實際顯示「狀態：發生未知的驗證錯誤」而失敗，總計 8/9、exit 1。失敗直接來自 `GetValidationMessage` 缺少 SideInvalid 分支。
- GREEN：在 ViewModel switch 新增 `SideInvalid` case，回傳「狀態：買賣方向不合法」；測試也確認 Orders 維持 0。再次驗證後 Build 0 warnings、0 errors，9/9 Tests PASS、FINAL PASS、exit 0。
- 變更僅含 ViewModel 訊息分支、對應測試與本紀錄；未新增套件、未修改 Core、未設定 remote、未 push。下一個最小任務：補充其他現有 `OrderValidationError` 的訊息回歸覆蓋，或轉入計畫中的狀態流轉。

### 驗證稽核更正

- 稽核確認上一個終端摘要的 Baseline `6/6` 為誤植；`8eae922` parent 的實際測試數為 8，故本任務正確紀錄為 Baseline 8/8、RED 8/9、GREEN 9/9。
- 本次目前版本 `.\verify.cmd`：BUILD PASS、0 warnings、0 errors、9/9 Tests PASS、FINAL PASS、exit 0。此更正只修改學習紀錄，未修改程式碼或測試。

## Automation policy (2026-09-10)

- 建立有界、可中斷、可恢復的自動開發批次規則與執行模板；本次未修改正式程式碼、測試或專案設定。
- 初始基線與文件修改後的完整 `.\verify.cmd` 均為 BUILD PASS、0 warnings、0 errors、9/9 Tests PASS、FINAL PASS、exit 0。
- 批次規則要求明確啟動、獨立分支、最多 3 個任務或 60 分鐘、RED/GREEN、完整驗證、原子 commit，並在歧義或阻塞時停止等待使用者。

## Bounded batch 2026-09-10：Sell 回歸覆蓋

- 批次分支：`codex/batch-20260910-1448`；起始 commit：`2343103`。
- 依 LEARNING_PLAN 選擇 `Validate_ValidSellRequest_ReturnsNone`，使用合法 Symbol、Price、Quantity 與 `OrderSide.Sell`，驗收為回傳 `OrderValidationError.None`。
- 新測試執行後立即通過，未產生 RED；這證明既有 `OrderValidator` 已包含 Sell 白名單行為，因此不修改正式程式碼。
- GREEN／完整驗證：BUILD PASS、0 warnings、0 errors、10/10 Tests PASS、FINAL PASS、exit 0。
- 本批次完成 1 個測試缺口任務後停止；未執行其他候選，未新增套件、未改架構、未 merge、未 push。
- 任務 commit：`b5e3059 test: cover valid sell order side`；批次紀錄已補上最終驗證狀態。

## Bounded batch 2026-09-10：null Symbol 回歸覆蓋

- 第二批分支：`codex/batch-20260910-2316`；Type B（回歸／特性測試）。
- 新增 `Validate_NullSymbol_ReturnsSymbolRequired`：使用正式 `OrderValidator`，Symbol 為 null，Side／Price／Quantity 合法，明確斷言 `OrderValidationError.SymbolRequired`；與空字串及純空白案例不同。
- Type B 不要求 RED；測試直接通過，未修改正式程式碼。
- 完整驗證：BUILD PASS、0 warnings、0 errors、11/11 Tests PASS、FINAL PASS、exit 0。

## Bounded batch 2026-09-10：Symbol PropertyChanged 回歸覆蓋

- Type B 測試先檢查 XAML 的 `Text="{Binding Symbol, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}"` 與 `MainWindowViewModel.Symbol` 的 `SetProperty` 實作。
- 新增 `Symbol_SetToDifferentValue_RaisesPropertyChangedForSymbol`，訂閱正式 ViewModel 的 `PropertyChanged`，將 Symbol 從 `2330` 設為 `0050`，並斷言事件名稱為 `Symbol`；未修改正式程式碼。
- Type B 不要求 RED；測試直接通過。完整驗證：BUILD PASS、0 warnings、0 errors、12/12 Tests PASS、FINAL PASS、exit 0。
- 任務 commit：`f670f61 test: cover symbol property notification`；第二批完成兩個 Type B 任務後停止，未修改正式程式碼。

## Day 1-7：ClearCommand 重設輸入狀態（2026-09-10）

- Type A 需求來源：使用者明確要求 ClearCommand 清除輸入與驗證訊息、重設 Symbol／Price／Quantity／Side，同時保留既有 Orders。
- RED：`ClearCommand_ResetsInputsAndMessage_ButPreservesOrders` 使用正式 MainWindowViewModel 與 ClearCommand，先建立一筆訂單並產生驗證訊息；Build PASS，既有 12 題通過，新測試因 Symbol 保留空白而失敗（12/13，exit 1）。
- GREEN：ClearInputs 透過既有 property setter 將 Symbol 設為空字串、PriceText／QuantityText 設為 `"0"`、SelectedSide 設為 Buy、StatusMessage 設為空字串；未修改 SubmitOrder 或清除 Orders。
- GREEN 驗證：BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。

### Test Quality Correction

- Reviewer 指出原測試將 Symbol 設為空白後在 `CanExecute` 為 false 時呼叫 Execute，非空訊息其實沿用先前成功提交結果。
- 修正為合法 Symbol／Price／Quantity 與 `(OrderSide)999`，先斷言 `SubmitCommand.CanExecute(null)` 為 true，再執行並精確斷言「狀態：買賣方向不合法」；未宣稱產生新的歷史 RED。

### Test Quality Correction 2

- Reviewer 指出 `Assert.AreSame` 只能保護訂單物件身分；測試現已保存並比較既有訂單的 Symbol、Side、Price、Quantity、Status 五個欄位，並保留 count、collection index 與 AreSame 驗證。
- 因此 ClearCommand 後既有訂單的身分與資料內容都受到明確保護。
- 第三次唯讀 Reviewer 審查通過，確認五個 Order 欄位、Orders 數量、索引與物件身分均有驗證；無高、中、低風險問題。
- 測試品質修正 commit：`b8e20e6 test: verify clear preserves order data`；文件收尾 commit 不在自身內容記錄 hash。

## Project-level Agents and safety hooks (Type D)

- Added project-only agent configuration and two read-only agents.
- Added PreToolUse Git guard and PostToolUse diff-check warning hook; neither runs Build, Test, or commit.
- Validation scope includes TOML/JSON/PowerShell syntax checks, synthetic safe and blocked command cases, clean diff-check path, and full `.\verify.cmd`.
- Hooks remain pending user review and trust through `/hooks`; no claim is made that Codex has loaded or trusted them.

## Phase B：隔離 Worktree Bounded Batch 啟動器（2026-09-11，Type D）

- 目標：建立 PowerShell 5.1 單次啟動器、固定 Type A bounded-batch Prompt 與 TEMP 自我測試；不修改正式程式碼、正式測試、Solution、csproj、依賴、Agents、Hooks 或 verify.cmd。
- Expected Files：`tools/Start-CodexBoundedBatch.ps1`、`tools/Test-CodexBoundedBatch.ps1`、`docs/AUTOMATION_BATCH_PROMPT.md`、`AGENTS.md`、`docs/AUTOMATION_POLICY.md`、本紀錄。不需修改 .gitignore 或既有 RUN_TEMPLATE。
- 起始：master／`ea430b04f1a563873dbb36df936f02715d797bad`，working tree clean；設定分支 `codex/setup-bounded-batch-runner-20260911-0228`。
- 起始僅一次 `.\verify.cmd`：VS2019 MSBuild 16.11.6、VSTest 16.11.0、Debug／Any CPU；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。
- 實作：嚴格 master／clean／baseline gate、外部 sibling worktree、固定版本控制 Prompt、workspace-write、Codex 輸出與結束碼、直接 Batch 驗證與旁置 JSON 紀錄；成功或失敗皆保留結果供人工審查。忽略的本機 packages 複製至 worktree，不下載套件。
- Hooks 實際整合測試在 Windows standalone 0.154.0 失敗，Active／trusted 不等於執行攔截。主要隔離與審查依靠 branch、外部 worktree、sandbox、驗證與 Reviewer；共用 Git metadata 與指令式時間限制仍是已知限制。
- 使用者已明確調整驗收：正式設定分支被拒絕算 PASS；成功 PrepareOnly 與失敗／碰撞情境在唯一 TEMP fixture 驗證。正式 master 成功整合測試延後至人工決定合併後；本輪不得執行 codex exec。
- 初次 Parser：PowerShell 5.1.26100.9444，兩支腳本均 0 syntax errors。首次自我測試尚未載入腳本即被預設 ExecutionPolicy 拒絕；已檢查所有 scope 均 Undefined，不宣稱測試失敗案例已執行。
- 使用者授權僅本輪獨立測試子程序使用 RemoteSigned。實際完整命令：`powershell.exe -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "D:\Code\TradingPractice\tools\Test-CodexBoundedBatch.ps1" -CheckSetupBranch`；TEMP 子程序繼承程序範圍政策，未修改正式啟動器。
- 自我測試 12/12 PASS、exit 0：非 Git、非 master、dirty、baseline exit 7、branch／directory 碰撞、重複啟動、安全 PrepareOnly、worktree verify exit 9 保留結果、sentinel 與正式設定分支拒絕均符合預期。成功案例來源含空白路徑，驗證 source master／HEAD／clean 不變、套件複製、baseline 與 worktree verify 各一次。
- TEMP 成功 worktree：`C:\Users\<user>\AppData\Local\Temp\codex-bounded-test-3e812a08ac9f4645b04ee0979e074e88\source with spaces-batch-20260911-120000`；branch `codex/batch-20260911-120000`；HEAD `06a1eeae139aa95443b891b2f896cfdff4cc7ce2`。測試最後確認完整 TEMP root 與非 reparse point 後清除，exists=False；正式專案沒有建立 batch worktree。
- 本輪沒有呼叫 codex exec：所有啟動器測試均為 PrepareOnly；TEMP wrapper 的 Get-Command sentinel 未觸發，Git 命令稽核沒有 merge／push；CodexExitCode 為 null，worktree HEAD 保持 fixture baseline。
- ExecutionPolicy 前後完全一致：MachinePolicy、UserPolicy、Process、CurrentUser、LocalMachine 均 Undefined；僅測試子程序 RemoteSigned，未執行 Set-ExecutionPolicy、Unblock-File 或 Bypass。
- 最終 Parser：PowerShell 5.1.26100.9444，兩支腳本均 0 syntax errors。唯一一次最終 `.\verify.cmd`：VS2019 MSBuild 16.11.6、VSTest 16.11.0、Debug／Any CPU，BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。
- `git diff --check` 通過，exit 0；LF／CRLF 提示不是 Build warning。唯讀 trading_reviewer 獨立審查：沒有高、中風險，1 項低風險；未觸及本輪中／高風險停止門檻。
- Reviewer 低風險缺口：若來源在執行中異動，finally 的 Assert-Source 會使 worktree FinalHead／WorkingTreeStatus 查詢跳過；啟動器仍失敗並保留 worktree／紀錄，但人工須執行 `git -C "<worktree>" rev-parse HEAD` 與 `git -C "<worktree>" status --short` 補查。本輪保留此限制，後續明確授權再修正。
- 依授權以單一用途設定分支 commit 收尾；當前紀錄不追逐自身 commit hash，hash 由最終 git log／報告保存。不 merge、不 push；master 仍為起始 HEAD。
- 下一個最小任務：使用者審查設定分支並決定是否合併，之後在 clean master 執行正式 PrepareOnly；本輪不提前執行。正式 Codex 執行路徑本輪僅靜態審查，未作真實開發批次整合測試。

## Phase B 摘要修正（2026-09-11，Type D）

- 起始 branch：`codex/setup-bounded-batch-runner-20260911-0228`，HEAD `b1fd49fd468ec801f13d197a918fba5534f78567`，working tree clean；master 為 `ea430b04f1a563873dbb36df936f02715d797bad`。
- 確認前次 Reviewer 問題存在：原 finally 先 Assert-Source，來源異動會跳過 worktree HEAD/status 查詢。Expected Files 僅兩支 `tools/*CodexBoundedBatch.ps1` 與本紀錄；不修改業務程式、正式測試、Prompt、Hooks 或安全條件。
- 修正：分別從 batch worktree 與 source 的實際 Git root 收集最終狀態，再執行原來源不變條件檢查。摘要包含實際 batch branch、完整路徑、HEAD、porcelain v1（含未追蹤檔案）與 clean 布林值，以及來源最終 branch／HEAD／status。讀取失敗欄位明示 UNKNOWN 與路徑／原因，保留所有結果並回傳失敗。
- Git 輸出僅去除結尾換行，保留 porcelain 前導空白。Detached HEAD 顯示 DETACHED。摘要收集不執行任何修改或清除。
- 新增五個 TEMP 回歸案例：Branch、Head、Dirty、BatchUnavailable、SourceUnavailable；模擬在 worktree verify 完成後改變來源，對比真實 batch HEAD 與精確 porcelain，確認 dirty／UNKNOWN、來源最終狀態及結果保留。
- 測試初期三次失敗來自 fixture 的 PowerShell script scope 旗標，第三次補摘要診斷確認原因；修正為共用狀態物件後 16/16 PASS、exit 0。不將 fixture 失敗宣稱為有效 RED 證據；本項為 Type D。
- 實際命令：`powershell.exe -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "D:\Code\TradingPractice\tools\Test-CodexBoundedBatch.ps1"`。未使用 CheckSetupBranch，本輪所有啟動器測試僅在唯一 TEMP repository。PrepareOnly sentinel 確認未呼叫 codex exec、merge、push。
- 最後 TEMP root `C:\Users\<user>\AppData\Local\Temp\codex-bounded-test-0d66c87696e44713a0a256e83c567a4a` 已確認完整路徑後清除（exists=False）；前面失敗測試的 TEMP root 亦已清除。
- PowerShell 5.1.26100.9444 Parser：兩支腳本均 0 syntax errors。`git diff --check` 通過。唯一一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。
- ExecutionPolicy 前後 MachinePolicy／UserPolicy／Process／CurrentUser／LocalMachine 全為 Undefined；RemoteSigned 只用於獨立測試子程序，沒有永久設定變更。
- trading_reviewer 增量唯讀審查通過：沒有高、中、低風險，確認原摘要缺口已修正，五項回歸斷言有意義且安全條件未放寬。依授權建立單一修正 commit；當前紀錄的 commit hash 由最終報告與 git log 保存，不追逐自身 hash。
- 下一個最小任務仍為人工審查設定分支、決定是否合併，再於 clean master 執行 PrepareOnly；本輪不 merge、不 push，不執行真實 Codex 批次。

## Phase B 外部儲存位置修正（2026-09-11，Type D）

- 起始 clean master／`daa109442b988617847e1e1929f7ba05729a79ee`；修正分支 `codex/fix-bounded-batch-storage-20260911-034820`。根因是舊版假設 repository parent 可寫，正式 PrepareOnly 在建立 `D:\Code\TradingPractice-batch-<timestamp>.run` 時被拒；baseline 已成功，並非 Build/Test 問題。
- Expected Files：`tools/Start-CodexBoundedBatch.ps1`、`tools/Test-CodexBoundedBatch.ps1`、`docs/AUTOMATION_POLICY.md`、本紀錄；另最小更新 AGENTS.md 的 sibling 字樣，避免新儲存規則與專案指令矛盾。不修改正式程式、正式測試、Solution、csproj、依賴或 Hooks。
- 先新增 LocalAppData 路徑回歸測試，對舊版確認真正失敗：`FAIL: Default records must be in LocalAppData`、exit 1；舊版 PrepareOnly 成功但紀錄仍存於 repository parent，故斷言失敗直接對應缺少行為。失敗 TEMP 已清除。
- 最小修正：預設 roots 由 LOCALAPPDATA 組合 `OpenAI\Codex\worktrees\<repo>` 與 `OpenAI\Codex\runs\<repo>`；支援 WorktreeRoot／RunRecordRoot。驗證完整外部路徑、拒絕來源內路徑／重疊／reparse point／磁碟根目錄；兩 root 都通過建立與寫入探測後才進 baseline 與 Git 建立流程。探測檔案由 DeleteOnClose 清除，不刪除批次結果。
- 新測試：預設 LocalAppData、自訂可寫 roots、檔案占用 worktree／record root、兩種來源內路徑、等同來源、相對路徑、磁碟根目錄與重疊 roots；失敗均確認沒有 branch／worktree／部分 run record。TEMP 子程序覆寫 LOCALAPPDATA 至本次唯一 TEMP root，正式 LocalAppData 與 master 不受測試寫入。
- 本輪不要求 administrator、不修改 ACL、不變更 ExecutionPolicy；測試僅以已授權獨立子程序 `powershell.exe -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "D:\Code\TradingPractice\tools\Test-CodexBoundedBatch.ps1"` 執行，不呼叫 codex exec。
- 最終 Parser：PowerShell 5.1.26100.9444，兩支腳本均 0 syntax errors；自我測試 26/26 PASS、exit 0（新增 10 個儲存案例，保留原有 16 個）。TEMP `codex-bounded-test-4fd32a234dba46058cd8241264b4d3ef` 已確認完整路徑並清除，exists=False；先前 RED 與 25/25 中間版本的 TEMP 亦已清除。
- 本輪唯一一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。`git diff --check` 通過。ExecutionPolicy 前後五個 scope 均 Undefined。
- trading_reviewer 增量唯讀審查通過：沒有高、中、低風險；確認 roots 預檢先於批次結果建立，測試斷言有意義、安全條件未放寬。依授權建立單一修正 commit，其 hash 由 git log 與最終報告保存；master 保持起始 HEAD，不 merge、不 push、不修改 ACL。
- 已知限制：本輪成功案例使用 TEMP 內模擬 LocalAppData，正式使用者路徑的 PrepareOnly 待人工整合後驗證；無效根目錄案例使用檔案占用等情境，不為製造權限失敗而修改 ACL。既有 RepositoryPath 預設參數問題不在本次儲存修正範圍，文件改用已支援的明確 RepositoryPath。下一個最小任務為人工審查並決定是否合併，再驗證正式 PrepareOnly；不自動 merge／push。

## Phase B 外層提交與無任務結束（2026-09-12，Type D）

- 起始 clean master：`d4032291d26aacc42b8f84f18f5f6e05b3a6d07a`；修正分支 `codex/fix-bounded-batch-finalization-20260912-000624`。目標是保留 linked worktree，但由外層 PowerShell 完成提交，避免內層 workspace-write 無法建立來源共用 .git/worktrees/index.lock。
- Expected Files：兩支 `tools/*CodexBoundedBatch.ps1`、AGENTS.md、docs/AUTOMATION_BATCH_PROMPT.md、docs/AUTOMATION_POLICY.md、docs/AUTOMATION_RUN_TEMPLATE.md、本紀錄。模板只補啟動器模式的外部證據說明，以避免要求在 repository 新增未追蹤紀錄。沒有正式程式、正式測試、Solution、csproj、Hooks 或依賴修改。
- 內層只分析／修改／回報，禁止 Git stage／commit／merge／push；外層使用 CLI help 確認支援的 output-last-message 保存 result.json。機器結果為 COMPLETED／NO_ELIGIBLE_TASK／FAILED；政策違規回報 FAILED_POLICY。外層逐檔 literal stage，固定 timestamp commit message，從不執行回傳命令文字。
- 提交條件包含 Codex exit 0、Reviewer APPROVED、ExpectedFiles 與實際變更完全一致、沒有未追蹤檔案、未改 branch／HEAD／index、允許的既有 tracked 檔案、完整 verify／diff check、驗證及 staging 前後內容不变、來源 clean master branch／HEAD／status 不變。新檔案、刪除、rename、專案／設定／Harness 修改不適用；違規保留現場。變更驗證基礎設施時拒絕執行 verify。
- NO_ELIGIBLE_TASK 僅在 clean worktree 與驗證成功時回傳成功；不更新 LEARNING_LOG、不在 repository 建立 AUTOMATION_RUN、不建立空 commit。摘要及模板證據保存在外部 Records；commit 失敗保留 staged files、worktree、branch、Records。
- 自我測試只用唯一 TEMP repository 與 native CMD／PowerShell stub；PrepareOnly command sentinel 仍保留。首次新測試因 stub 將 CLI 尾端 `-` 傳至 PowerShell File 參數失敗，並揭露 script-local LASTEXITCODE null 會遮蔽原生程序 exit code；釐清後修正 stub 傳參與 exit-code 初始化，35/35 通過。這是 Type D 測試除錯紀錄，不宣稱為業務 RED。
- 實際測試命令：`powershell.exe -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "D:\Code\TradingPractice\tools\Test-CodexBoundedBatch.ps1"`；沿用已授權的程序政策，子程序繼承，沒有 Set-ExecutionPolicy、Unblock-File、Bypass 或 ACL 修改。正式 Codex 僅查詢 `exec --help`，没有啟動開發批次；所有執行路徑案例由 TEMP stub 取代。
- PowerShell 5.1.26100.9444 Parser：兩支腳本均 0 syntax errors；本輪唯一一次正式 `.\verify.cmd`（cmd.exe 直接執行）：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0，BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。未重跑正式 verify。
- 接續 Reviewer 唯一低風險意見，先為 RunSourceBranch／RunSourceHead／RunSourceDirty 加入 `FAILED_POLICY`、不建立 commit、保留 worktree／Records 的明確斷言；實作前於 RunSourceBranch 取得預期 RED（仍分類為 FAILED），TEMP fixture 隨即清除。最小修正只為 `Assert-Source` 的 branch／HEAD／status 偏移保留原原因並加上 `FAILED_POLICY:`；PowerShell 5.1 Parser 0 syntax errors，完整 TEMP／stub 自我測試 40/40 PASS，三個 source-interference 案例均通過，`git diff --check` 通過。
- 啟動器變更後重新執行一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。獨立 Reviewer 發現 finally-only 的來源完整性偏移仍會落為一般 FAILED；既有兩個 batch worktree 保持原狀，master ref 保持起始 HEAD，不 merge、不 push，真實 Codex 批次不在本輪驗證範圍。
- finally-only 回歸案例以 clean NO_ELIGIBLE_TASK 路徑執行，在 final source state 快照完成後才建立 fixture source untracked 檔；排除數次未正確命中 finally 時序的 fixture 嘗試後，實作前取得可信 RED：摘要為 FAILED 而非 FAILED_POLICY，TEMP 皆安全清除。最小修正抽出既有 `FAILED_POLICY:` 判斷供主 catch 與 final catch 共用，保留完整錯誤；一般錯誤不升級，先有一般錯誤再發現政策違規時不會降級。PowerShell 5.1 Parser 0 syntax errors，完整 TEMP／stub 自我測試 41/41 PASS；early branch／HEAD／status 與 finally-only 四案均為 FAILED_POLICY，`git diff --check` 通過。再次執行本輪唯一一次 `.\verify.cmd`：Debug／Any CPU、BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。最終 trading_reviewer 完整唯讀審查通過，沒有高、中、低風險，可建立指定單一 commit。

## Phase B model 與 reasoning effort 明確化（2026-09-12，Type D）

- 起始 clean master／`84d56918db5fa818706043811170884e4b9f7522`；分支 `codex/configure-bounded-batch-model-20260912-014229`。Expected Files：`tools/Start-CodexBoundedBatch.ps1`、`tools/Test-CodexBoundedBatch.ps1`、`docs/AUTOMATION_POLICY.md`、本紀錄；沒有產品、正式測試、Solution、csproj、Framework、Platform、套件或全域設定變更。
- 本機 `codex-cli 0.154.0` 的 `codex exec --help` 確認 `--model <MODEL>` 與 `--config <key=value>`；本機 `debug models --bundled` 確認 `gpt-5.6-sol` 支援 low／medium／high／xhigh／max／ultra。啟動器預設 `gpt-5.6-sol`／`medium`，並在 baseline、batch branch、worktree 前用 bundled catalog 驗證 model 與其 reasoning effort。
- RED：只加入回歸測試時，PrepareOnly 摘要缺少 Model／ReasoningEffort，明確失敗 `FAIL: PrepareOnly summary records default model and reasoning effort`、exit 1；TEMP root 已清除，exists=False。後續數次失敗來自 fixture 的 StrictMode 純量計數、CMD 參數重解析與 audit 檔混用，均在 TEMP 清除後修正，不另宣稱為需求 RED。
- 最小實作新增 `-Model`／`-ReasoningEffort`，將已驗證的值以 PowerShell argument array 傳入 `exec --model <Model> --config model_reasoning_effort=<ReasoningEffort>`；不使用 Invoke-Expression。摘要包含實際 Model／ReasoningEffort，PrepareOnly 只查 bundled catalog、不呼叫 exec。空白、未知 model 或該 model 不支援的 effort 在 baseline 與任何 batch 結果建立前失敗。
- TEMP 測試改用只轉送 argv 的原生 fixture executable 與 PowerShell stub；確認預設、gpt-6-astra／high 覆寫、具空白與分隔符的 model 仍為單一 argument、沒有命令注入、PrepareOnly 無 exec、正式 stub 收到正確值，以及 source master／HEAD／status 不變。完整自我測試 46/46 PASS，TEMP cleanup exists=False；sentinel 確認沒有解析或呼叫真實 Codex exec，也沒有 merge／push。
- PowerShell 5.1 Parser：兩支腳本均 0 syntax errors。`git diff --check` 通過。唯一一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。
- 已知限制：model 可用性依目前 CLI 0.154.0 bundled catalog 判定；帳戶或服務端在實際執行時仍可能拒絕，屆時沿用既有失敗保留流程。下一個最小任務是人工審查本分支並決定是否 fast-forward 合併；本輪不 merge、不 push、不執行正式 bounded batch。

## Phase B Codex executable 多重解析修正（2026-09-12，Type D）

- 起始 clean master／`2c61124aac7179b98bf43326b3b4fd0582db7280`；修正分支 `codex/fix-codex-command-resolution-20260912-021821`。Expected Files：`tools/Start-CodexBoundedBatch.ps1`、`tools/Test-CodexBoundedBatch.ps1`、`docs/AUTOMATION_POLICY.md`、本紀錄；不修改產品、正式測試、Solution、csproj、套件、PATH 或全域 config。
- 根因是 PowerShell 對 `Get-Command codex.exe -CommandType Application` 回傳兩個 Application 時，舊實作直接讀取集合的 Source，之後隱式轉成含兩個路徑的單一不可執行字串。正式 PrepareOnly 因此在 baseline、Records、branch/worktree 前安全失敗。
- RED：TEMP fixture 依序回傳兩個真實存在的 `codex.exe`，舊實作得到 `FAIL: Two-candidate PrepareOnly succeeds and records its summary`，錯誤明列兩個被串接的路徑；exit 1，TEMP root 清除後 `exists=False`。
- 最小修正明確列舉 Application 候選，依 PowerShell/PATH 輸出順序選取第一個可轉為完整路徑且存在的檔案；無有效候選時在 baseline 及任何 batch 結果建立前失敗。摘要記錄 `CodexExecutable`，bundled catalog 與 exec 共用該單一字串路徑。
- TEMP native stub 覆蓋單一候選、兩候選優先順序、含空白路徑、首候選不存在、完全找不到、PrepareOnly 不呼叫 exec，以及 catalog/exec 使用同一路徑；完整自我測試 49/49 PASS，TEMP cleanup `exists=False`。所有 Codex 執行案例只使用 fixture executable，沒有呼叫真實 `codex exec`。
- PowerShell 5.1 Parser：兩支腳本均 0 syntax errors；`git diff --check` 通過。本輪唯一一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。不執行真實 PrepareOnly 或正式 bounded batch。

## Pending 訂單取消規則（2026-09-12，Type A）

- 權威 TaskFile：`PendingOrderCancellation.md`，SHA-256 `884BAA212FE3479525E2605F1E53D13B94CBB1A16907FC72409922490F80E075`。起始 clean master／`7a1b6de1af02390d89ec0d82f698a159274a1bce`；直接開發分支 `codex/add-pending-order-cancellation-20260912-043350`。
- Expected Files：`TradingPractice.Core/Models/Order.cs`、`TradingPractice.Tests/OrderValidatorTests.cs`、本紀錄。不修改 WPF、Command、ViewModel、OrderStatus、Status setter、輸入驗證順序、專案設定、套件或 bounded-batch 工具／政策。
- 唯讀 Explorer 確認 Core 的 Order 是最小且正確的商業規則位置，既有程式與測試均沒有取消行為，三個 Expected Files 足夠。
- 先在既有測試檔新增獨立 `OrderCancellationTests`。第一次測試專案建置除預期 CS1061 外，也發現測試缺少 `using System`；補正測試編譯問題後再次執行，得到可信 RED：exit 1，六處錯誤全部為 `Order` 缺少 `TryCancel()` 的 CS1061，正式程式碼尚未修改。
- 最小實作：`TryCancel()` 僅在 `Pending` 將狀態改為 `Cancelled` 並回傳 true；Submitted、PartiallyFilled、Filled、Rejected、Cancelled 及未定義 enum 均回傳 false且保留狀態，不拋例外。
- GREEN：測試專案 build exit 0；VSTest 22/22 PASS。測試涵蓋 Pending 成功、重複取消、五種非 Pending 狀態、未定義 enum，以及 OrderId、CreatedAt、Symbol、Side、Price、Quantity 不變。
- 完整驗證：`git diff --check` PASS；本輪唯一一次 `.\verify.cmd` 為 BUILD PASS、0 warnings、0 errors、22/22 Tests PASS、FINAL PASS、exit 0。

## Phase B：安全 TaskFile 輸入（2026-09-12，Type D）

- 起始 clean master／`8433b2d704d2070400253541a39d3500fd12deb4`；修正分支 `codex/add-bounded-batch-task-file-20260912-025927`。Expected Files：`tools/Start-CodexBoundedBatch.ps1`、`tools/Test-CodexBoundedBatch.ps1`、`docs/AUTOMATION_BATCH_PROMPT.md`、`docs/AUTOMATION_POLICY.md`、本紀錄；未修改產品、正式測試、Solution、csproj、套件或全域設定。
- RED：測試先以絕對 UTF-8 任務檔呼叫 TEMP runner；舊啟動器因沒有 `TaskFile` 參數得到 `NamedParameterNotFound`，exit 1，TEMP root 清除後 `exists=False`。未建立正式 branch/worktree/Records，未呼叫真實 `codex exec`。
- 實作在 executable resolution、baseline 及任何儲存/Git 副作用前，以唯讀 FileStream 擷取最多 64 KiB 的一般本機檔案，拒絕相對/遺失/目錄/reparse/空白/超限/無效 UTF-8，保存 raw bytes、嚴格解碼文字及 SHA-256。固定 Prompt 與帶 byte length/hash 的 User-approved task snapshot 只從記憶體組合。
- 原始 bytes 原樣寫入外部 `Records/task.md` 並驗 hash；summary 記錄 TaskFile、byte length、初始、exec 前後、commit 前、finally 與 record hashes。初始 snapshot 與所有來源 hash 都從同一個 `FileMode.Open`／`FileAccess.Read`／`FileShare.Read` handle 以 Seek 重讀；handle 從前置驗證跨越 baseline、Records、worktree、exec、verify、commit 與最終檢查，最後才由最外層 finally 釋放。
- Windows PowerShell 5.1 的 native string pipeline 不能可靠保存非 ASCII stdin；正式 exec 改由 `ProcessStartInfo` 直接啟動同一個已驗證 executable，逐項套用 Windows argv 引號規則、不經 shell，並直接寫入 UTF-8 bytes。TEMP 測試以中文、多行、引號與 shell metacharacters 證明 stdin 完整且不執行注入內容。
- Reviewer 首次指出 completed 的 commit 前 hash 與 finally 間仍可能先 commit 後失敗。新增 RED 在 commit 攔截點成功改寫 TaskFile：Result `FAILED_POLICY`，但 batch HEAD 已從起始值前進，具體錯誤為 `TaskFile changed at finally`；exit 1，TEMP cleanup `exists=False`。
- 持續 sharing lock 修正後，完整 TEMP/native-stub 自我測試 65/65 PASS、exit 0；commit 邊界的寫入、取代、刪除全被拒絕且只建立一個成功 commit，所有 hashes 一致。受控 commit 前 expected-hash 不一致為 `FAILED_POLICY` 且 HEAD 不變；PrepareOnly、NO_ELIGIBLE_TASK、COMPLETED、FAILED、verify/exec/commit 例外都在結束後允許 TaskFile 寫入與刪除。有效與無 TaskFile、九種前置拒絕、raw record、UTF-8 stdin、argument isolation、相同 catalog/exec executable、source 不變及既有案例皆通過。最後 TEMP root 已安全清除，`exists=False`；所有執行案例只使用 fixture executable。
- PowerShell 5.1 Parser：兩支腳本均 0 syntax errors；`git diff --check` 通過。本輪唯一一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、13/13 Tests PASS、FINAL PASS、exit 0。不執行真實 PrepareOnly 或正式 bounded batch。

## 一般互動式教學回報格式（2026-09-12，Type D）

- 起始 clean master／`41e660b5824844929c310bc2e8c8aac6224919fe`；分支 `codex/add-interactive-teaching-report-format-20260912-150722`。Expected Files：`AGENTS.md`、本紀錄；沒有產品程式或測試程式變更。
- `AGENTS.md` 新增九段教學回報順序，以及技術名詞解釋、PASS 類型與未執行測試的表達規則；規則只適用於對人呈現的一般互動式回報。
- bounded batch 內層 `codex exec`、單一 JSON 機器結果、Explorer／Reviewer 結構化輸出及其他 exact output format 優先遵守原契約，禁止在 JSON 前後加入教學文字；既有自動化 Prompt 與安全政策未修改。
- 本任務為 Type D，不製造產品 RED。依現行 Type D 完整驗證要求執行一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、22/22 Tests PASS、FINAL PASS、exit 0。
- 最終 `git diff --check` 通過；首次唯讀 Reviewer 審查僅指出本紀錄仍把已完成檢查寫成未來步驟，其餘範圍、機器輸出契約、結構化輸出及上下文負擔均無風險。最小更正後重新審查；下一步為等待使用者決定是否合併，不 merge、不 push。

## AI 任務需求模板（2026-09-13，Type D）

- 起始 clean master／`1d295b6ac75fa572bb7857623ade6eab9ffa8e79`；分支 `codex/add-ai-task-brief-template-20260913-182859`。Expected Files：新增 `docs/AI_TASK_BRIEF_TEMPLATE.md`、修改本紀錄；沒有產品程式或測試程式變更。
- 模板依專案既有 TaskFile 與自動化政策，將需求分為 Goal、來源與現況證據、產品規則、輸入輸出、錯誤與邊界、Non-goals、可測驗收、Expected Files、授權界線、驗證計畫及就緒檢查。
- 未決產品問題必須保留為 analysis only；公開 API、資料格式、套件／Framework、架構、檔案與 Git 操作均要求寫出明確授權。`AGENTS.md` 與安全政策保持優先，模板不修改 bounded-batch Prompt 或執行契約。
- 本任務為 Type D，不製造產品 RED。完整 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、22/22 Tests PASS、FINAL PASS、exit 0。
- 下一個最小任務：人工審查本次單一文件 commit，決定是否 fast-forward 合併；不自動 merge 或 push。

## OrderValidator 多欄位錯誤優先順序（2026-09-14，Type B）

- 權威 TaskFile：`OrderValidatorErrorPriority-Execution.md`，SHA-256 `484C279B0C05CEB257C93CCE29FF6C072E9D7DB3664BE429EA4F4E8BA3CAD795`。起始 clean master／`b3c62ef5cbf932ac380caaae179c27841d63d8ee`；開發分支 `codex/add-order-validator-priority-tests-20260914-004212`。
- Expected Files：`TradingPractice.Tests/OrderValidatorTests.cs`、本紀錄。`OrderValidator.Validate()` 已依 Symbol、Price、Quantity、Side 回傳第一個錯誤，本任務只補回歸測試，不修改 `OrderValidator.cs` 或其他產品程式，因此分類為 Type B，不要求或製造 RED。
- 新增三個獨立 MSTest：全部無效時確認 Symbol 優先；Symbol 有效且其餘無效時以負 Price 確認 Price 優先；Symbol、Price 有效且 Quantity／Side 無效時以負 Quantity 確認 Quantity 優先。Side-only 繼續沿用既有 `Validate_UndefinedSide_ReturnsSideInvalid`，沒有新增重複測試。
- 第一次相關測試執行直接 3/3 PASS；測試專案 build exit 0、VSTest exit 0。這是既有行為被新測試正確觀察到的 Type B 證據，不是功能 GREEN，也沒有假的 RED。
- 本輪唯一一次完整 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、25/25 Tests PASS、FINAL PASS、exit 0。
- `git diff --check` PASS。唯讀 `trading_reviewer` 審查完整兩檔 diff：高、中、低風險皆為 0；確認三個 assertion 有效保護各層優先順序、既有 Side-only 測試未重複，且產品程式、公開 API 與專案設定均無修改。

## WPF Pending 訂單取消（2026-09-14，Type A）

- 起始 clean master／`28291b28ae1d970823604bce09d1f49858329676`；開發分支 `codex/add-wpf-order-cancellation-20260914-011230`。Expected Files：`TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs`、`TradingPractice.Wpf/MainWindow.xaml`、`TradingPractice.Core/Models/Order.cs`、`TradingPractice.Tests/MainWindowViewModelTests.cs`、本紀錄。
- 唯讀 Explorer 確認 `Order.TryCancel()` 已保存 Pending 到 Cancelled 的唯一商業規則；ViewModel 原本沒有 `SelectedOrder`／`CancelCommand`，DataGrid 也沒有選取繫結或取消按鈕。既有 `RelayCommand` 已支援 `CanExecuteChanged`，不需修改。
- 先新增 ViewModel 與 UI 可觀察性測試，正式程式尚未修改時取得可信 RED：測試專案 build exit 1，錯誤均為 `MainWindowViewModel` 缺少 `SelectedOrder` 或 `CancelCommand` 的 CS1061。
- 最小實作加入單選 DataGrid、TwoWay `SelectedItem`、防禦性 `CancelCommand` 與選取變更時的重新判斷；`Order.Status` 僅在值真正改變時送出 `PropertyChanged`，使取消狀態可立即顯示。取消仍只呼叫既有 `TryCancel()`，沒有把狀態轉換規則複製至 UI。
- 相關 GREEN：`MainWindowViewModelTests` 14/14 PASS；既有 `OrderCancellationTests` 9/9 PASS。涵蓋無選取、Pending、所有已定義非 Pending 狀態、防禦性重複執行、命令事件、集合順序與參考、其他欄位不變，以及 Status 的 UI 通知。
- 本輪唯一一次完整 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、34/34 Tests PASS、FINAL PASS、exit 0。
- `git diff --check` PASS。唯讀 `trading_reviewer` 審查完整五檔 diff：高、中、低風險皆為 0；確認命令生命週期、UI 通知、測試有效性、框架相容性與修改範圍均符合核准規則。

## WPF Pending 訂單送出（2026-09-14，Type A）

- 起始 clean master／`fa4395286819f8408debe03ec00209a11fbce822`；開發分支 `codex/add-wpf-order-submission-20260914-014737`。Expected Files：`TradingPractice.Core/Models/Order.cs`、`TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs`、`TradingPractice.Wpf/MainWindow.xaml`、`TradingPractice.Tests/OrderValidatorTests.cs`、`TradingPractice.Tests/MainWindowViewModelTests.cs`、本紀錄。
- 唯讀 Explorer 確認六個核准檔案足夠；既有 `Order.Status` 已支援 `PropertyChanged`，`RelayCommand` 已支援重新詢問事件，不需修改。現有建立 Pending 訂單的 `SubmitCommand` 與取消規則均保留。
- 先新增 Core `TrySubmit` 與 ViewModel `SendOrderCommand` 測試，正式程式尚未修改時取得可信 RED：測試專案 build exit 1、0 warnings、18 個 CS1061，全部直接指出兩個公開成員尚不存在。
- 最小實作讓 `Order.TrySubmit()` 僅將 Pending 改為 Submitted；ViewModel 防禦性呼叫該商業規則，選取變更或成功送出時重新詢問 Send／Cancel 命令。XAML 只在既有單選清單旁加入 `Send Selected` 按鈕。
- 相關 GREEN：測試專案 build 0 warnings／0 errors，`OrderSubmissionTests` 與 `MainWindowViewModelTests` 合計 31/31 PASS。涵蓋 Pending、重複送出、全部已定義非 Pending、未定義 enum、欄位與集合不變、命令狀態及 UI 通知。
- 本輪唯一一次完整 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、51/51 Tests PASS、FINAL PASS、exit 0。
- `git diff --check` PASS。唯讀 `trading_reviewer` 審查完整六檔 diff：高、中、低風險皆為 0；確認 Core 狀態規則、兩個 WPF 命令的重新判斷、UI 通知、測試品質、框架相容性與範圍均符合核准需求。

## WPF 執行期間語言切換（2026-09-14，Type A）

- 起始 clean master／`f6e4e5d1f9a1761bbf4e294e4c9856387e8f5bef`；開發分支 `codex/add-runtime-localization-20260914-020458`。Expected Files 限於 WPF 的 App／MainWindow／ViewModel、三份語言資源、localization manager、顯示 converter 與專案檔，Tests 的 ViewModel／新 localization 測試與專案檔，以及本紀錄；Core、商業規則、RelayCommand、Solution、Framework、Platform 與套件均不修改。
- 唯讀 Explorer 確認既有 App resources 為空、XAML 固定文字與 ViewModel 訊息尚未資源化，且傳統 csproj 必須明列新增的 Compile／Page 項目；現有 Tests 已可參考 WPF，不需新增 reference。
- 測試先行取得可信 RED：正式程式尚未加入 localization 類別時，測試專案 build exit 1，3 個錯誤均為缺少 `TradingPractice.Wpf.Localization`、`TradingPractice.Wpf.Converters` 或 `LocalizedDisplayConverter`。沒有破壞既有程式製造失敗。
- 最小實作加入 en-US、zh-TW、ja-JP 三份各 41 個相同 key 的 ResourceDictionary；英文為預設及 fallback，語言 ComboBox 可在執行期間切換。XAML 固定文字使用 DynamicResource；Side、OrderStatus 與語言名稱由 converter 依集中 key 轉換，Core enum 值保持不變。
- ViewModel 以 message key 與參數保存狀態訊息，切換語言時可重建目前訊息；只更新 CurrentUICulture，不改變 CurrentCulture，因此 PriceText／QuantityText 的既有解析規則不變。切換測試確認輸入、Orders、SelectedOrder、訂單狀態及 Submit／Send／Cancel／Clear 行為保持不變。
- GREEN：localization 與 MainWindowViewModel 相關測試 31/31 PASS；本輪唯一一次 `.\verify.cmd` 為 Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0，BUILD PASS、0 warnings、0 errors、60/60 Tests PASS、FINAL PASS、exit 0。
- 自動測試涵蓋資源 key 完整性、代表性三語翻譯、英文 fallback、切換通知、訊息立即重譯與狀態保存；後續使用者已人工確認三語主要 GUI 流程 PASS。不同 DPI、視窗大小與小尺寸螢幕仍沒有自動化視覺矩陣；第一版不保存語言選擇，重啟回到英文。

## 離線模擬行情（2026-09-14，Type A）

- 起始 clean master／`83095e58641e67b44c4fb8fcd95091dfe8d6db86`；開發分支 `codex/add-simulated-market-data-20260914-030247`。Expected Files 限於 Core 的 MarketQuote／simulator／csproj，WPF 的 MainWindow／ViewModel／三語資源，Tests 的 MarketData／ViewModel／Localization／csproj，以及本紀錄；Order 狀態規則、Validator、RelayCommand、Solution、Framework、Platform 與套件均不修改。
- 唯讀 Explorer 確認 Core 原本沒有行情模型或 service、ViewModel 沒有行情集合／timer／commands、XAML 與三語資源沒有行情區；既有 RelayCommand、LocalizationManager 與專案 reference 足夠重用，不需修改。
- 測試先行取得可信 RED：正式程式尚未加入功能時，測試專案 build exit 1、0 warnings、3 errors，均直接指出 `TradingPractice.Core.Services` 或 `ISimulationTimer` 尚不存在，沒有破壞既有產品功能製造失敗。
- Core 新增三筆固定模擬行情與可注入亂數／時鐘的 service；每次以 `((sample * 2) - 1) * 0.5%` 更新原有 MarketQuote，價格保持正數，Change／ChangePercent 始終相對初始價格，UpdatedAt 每次更新，且可變屬性送出 PropertyChanged。
- ViewModel 建立單一 DispatcherTimer adapter，預設停止、間隔一秒；Start／Stop command 以狀態防止重複啟停，tick 只協調 service 更新既有 ObservableCollection 項目。測試注入 fake timer、固定亂數與時鐘，不啟動視窗、不等待真實時間。
- 新行情區明確標示為模擬資料及非投資建議；三語各新增 8 個相同 key，總數由 41 增為 49。語言切換中的模擬可繼續，且測試確認行情物件、Orders、SelectedOrder、輸入、訂單狀態與語言選擇均不被重設。
- GREEN：MarketData、MainWindowViewModel 與 Localization 相關測試 37/37 PASS；本輪唯一一次 `.\verify.cmd` 為 Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0，BUILD PASS、0 warnings、0 errors、66/66 Tests PASS、FINAL PASS、exit 0。
- 自動測試未啟動真實 DispatcherTimer 或 WPF 視窗；功能完成後，使用者已人工確認實際模擬行情與執行期間三語切換的主要 GUI 流程 PASS。不同 DPI、視窗大小與小尺寸螢幕呈現仍未建立自動化視覺矩陣。

## TradingPractice MVP 作品包裝（2026-09-14，Type D）

- 起始 clean master／`b00836bc91bccbcb4637549b099acc35703e7e4f`；文件分支 `codex/package-trading-practice-mvp-20260914-034407`。Expected Files：新增根目錄 `README.md`、`docs/ARCHITECTURE.md`、`docs/INTERVIEW_GUIDE.md`，以及本紀錄；不修改產品、測試、Solution、csproj、自動化政策或工具。
- `README.md` 依實際程式整理 MVP 功能、三個 project、建置／執行／驗證方式、使用流程、訂單狀態與模擬行情圖、AI Agent 協作界線、已知限制與後續方向；repository 沒有真實截圖，因此只記錄未來補圖建議，沒有建立圖片或失效連結。
- `docs/ARCHITECTURE.md` 記錄 Core／Wpf／Tests reference 方向、MVVM 責任、訂單／localization／行情資料流、三種 UI 通知、兩張 sequence 圖、測試設計與架構限制。`docs/INTERVIEW_GUIDE.md` 提供 30 秒、2 分鐘、5 分鐘說法、Demo 順序、常見追問及人類／Agent 責任。
- 本任務為 Type D，不製造產品 RED；文件只描述已存在且可由程式與測試證明的功能，不宣稱真實行情、券商連線、持久化、登入、成交、持倉、損益或投資建議。
- 本輪唯一一次 `.\verify.cmd`：Debug／Any CPU、VS2019 MSBuild 16.11.6、VSTest 16.11.0；BUILD PASS、0 warnings、0 errors、66/66 Tests PASS、FINAL PASS、exit 0。提交前仍需完成 `git diff --check` 與唯讀 Reviewer；本輪不 merge、不 push。

## 第一階段離線交易契約與數量語意（2026-10-06，Type A）

- 學習目標：區分命令結果、核心接受、成交、取消生效，以及算術未成交與有效剩餘。起始為 clean master／`444a866cf18435d8a3c5f4b1a26044505f950206`；本輪依使用者要求保留分支，不暫存、不提交、不推送，不啟動 bounded batch。
- Expected Files：新增 `TradingPractice.Core/Integration/IOfflineTradingEnvironment.cs`、`OrderCommands.cs`、`OrderReport.cs`、`ReplayAdvanceResult.cs`，新增 `TradingPractice.Tests/OfflineTradingContractTests.cs`，修改 Core／Tests 兩份 csproj 的 Compile 清單及本紀錄。
- 唯讀 trading_explorer 確認既有 OrderSide／OrderStatus 可沿用，現有 Order 的 int 識別碼、int 數量及本機 TrySubmit 行為保持原狀。Core 契約使用 string／long、sealed class 與 getter-only 屬性，不加入 WPF 或 MarketReplayLab 參考。
- 測試先行 RED：正式契約尚未新增時，VS2019 MSBuild 建置 Tests 失敗，exit 1；3 個錯誤為 CS0234（缺少 Integration）與 CS0246（缺少 OrderReportKind／OrderReport），尚未執行測試。檢查後確認是缺少本次型別的預期編譯 RED，才加入實作。
- 最小實作：建構式拒絕負數、成交超原始、本次成交超累計、取消超未成交、回報種類／狀態矛盾及缺失錯誤診斷；減法檢查避免 long 加總溢位。取消快照固定原始 10、累計成交 4、取消 6、UnfilledQuantity 6、ActiveRemainingQuantity 0；非成交回報 LastFillQuantity=0、LastFillPrice=null。
- 介面文件約定：LoadReplay 建立新工作階段；僅 StartReplay 前可 SubmitLimitOrder；ID 以 session 為範圍、Ordinal 大小寫敏感；同步呼叫者執行緒於方法回傳前發布 OrderReported，序號從 1 遞增。Submitted 在此契約表示核心接受，OrderCommandResult 僅表達命令結果；回報時間正規化 UTC，未知時允許 null 並用事件序號排序。重複 client ID 拒絕且不覆寫原委託；重複取消採接受的 no-op、不重發事件。這些 session 行為僅為契約要求，本輪沒有 adapter 或執行環境實作。
- GREEN／完整驗證：`.\verify.cmd` 直接由 cmd.exe 執行，Debug／Any CPU 全方案 Build 0 warnings、0 errors，77/77 MSTest PASS、FINAL PASS、exit 0（原有 66 + 新增 11）。VS2019 MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal` exit 0；VSTest 執行 `TradingPractice.Tests/bin/AnyCPU/Release/TradingPractice.Tests.dll`，指定既有 MSTest 2.1.2 adapter，77/77 PASS、exit 0。實際 Debug 編譯器參數為 C# 7.3／.NET Framework 4.8。
- 已知缺口：播放生命週期、ID 登錄及跨回報序號遞增目前只有介面規格，測試不宣稱已驗證轉接層；沒有 GUI 或跨專案整合驗證。下一個最小任務：實作並測試只處理播放前送單及 Accepted 回報的轉接邊界。
- 收尾檢查：`git diff --check` 通過，五個新增檔也檢查無行尾空白；差異僅上述八檔。MarketReplayLab 原有兩個未提交檔案的 SHA-256 與任務開始一致，其 Git 狀態保持原狀。本輪未暫存、未提交、未推送、未切換分支。

## MarketReplayLab 最小離線轉接層（2026-10-06，Type A）

- 目標：以真實 CSV、factory、session、matcher 及 session 取消流程驗證買進 10 → 成交 4 → 取消 6 → 後續不成交。兩個 repository 保持 master；TradingPractice 上階段八檔契約工作及 MarketReplayLab 兩檔測試／紀錄變更均保留。本輪沒有修改上一階段契約、ViewModel、XAML、Order 或語系資源。
- 本輪 Expected Files：新增 `TradingPractice.Wpf/Integration/MarketReplayLabOfflineTradingEnvironment.cs`、`TradingPractice.Tests/MarketReplayLabOfflineTradingEnvironmentTests.cs`；修改 Wpf／Tests csproj 與本紀錄。Tests csproj 保留前階段 Compile 項目，再新增本輪測試。
- 唯讀 Explorer 確認真實 API：session 在建構時凍結委託清單；Advance 在回傳前已完成整批撮合；LimitOrder 會 Trim ID，取消保留 RemainingQuantity。轉接層載入實際 CSV 唯讀快照，StartReplay 用實際 ReplayMatchingSessionFactory 建立 session 並 Play；保留原委託順序與 Ordinal ID，前後空白 ID 明確拒絕以確保 CoreOrderId==ClientOrderId。
- 回報只依實際 executions 累計，不重新撮合；每次 Advance 保存批次前成交量，逐筆生成中間 PartiallyFilled／Filled 快照。取消透過 session.CancelOrder，取消量取呼叫前 RemainingQuantity；播放前取消使用同一批 aggregate references 的 Ready session，開始播放時重新建立包含全部已接受委託的 session。事件同步在呼叫者執行緒發出，不保證是 UI 執行緒。
- RED：先加入七個整合測試與 Compile 項目，VS2019 MSBuild 建置 Tests 得到 CS0234（Wpf.Integration 尚不存在）、exit 1；檢查確認為缺少轉接層的預期編譯 RED。加入轉接層及兩個相對 ProjectReference 後，相關測試 7/7 PASS。
- 首要案例明確斷言 Accepted／Fill／Cancelled 的 EventSequence 為 1／2／3；依序累計成交 0／4／4、取消 0／0／6、未成交 10／6／6、有效剩餘 10／6／0；第二筆 99×6 確實被處理但回報數維持 3。其餘測試覆蓋播放後新 ID 拒絕且無委託加入、單次 Advance 兩筆行情的中間快照、Ordinal／重複／空白 ID、播放前與重複取消、載入快照與失敗原子性、reload 重設、Sell 映射及生命週期。
- 建置診斷：最初 Release 方案建置雖成功，方案外參考卻回落為 Debug；單加 AdditionalProperties 未解決。檢查本機 Microsoft.Common.CurrentVersion.targets 的 AssignProjectConfiguration 後，Wpf 設 ShouldUnsetParentConfigurationAndPlatform=false，並由兩個外部 ProjectReference 傳遞 Configuration／AnyCPU／該設定，讓巢狀 Core 參考亦維持組態；未修改 MRL 專案或 TP solution。
- 最終驗證：`.\verify.cmd`（cmd.exe 直接執行）Debug／Any CPU 全方案建置 0 warnings、0 errors，84/84 Tests PASS、FINAL PASS、exit 0。MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary` 成功，0 warnings、0 errors；VSTest 執行 Release DLL、使用既有 MSTest 2.1.2 adapter，84/84 PASS。已用 SHA-256 確認 Release 測試輸出的兩個 MRL DLL 與 MRL bin/Release 完全相同。
- 保全檢查：MarketReplayLab 前後 HEAD、status、git diff --binary、cached diff 與全部 63 個受追蹤檔案 SHA-256 完全相同；只產生或更新被忽略的建置產物。TradingPractice `git diff --check` 通過；沒有暫存、提交、推送或切換分支。
- 尚待確認：本次指定 Submit CommandSequence=1、Cancel CommandSequence=2，但上一階段兩個 command 沒有 CommandSequence。已先回報並詢問是否最小擴充唯讀 long／正數驗證且保留舊建構式，或僅作測試步驟標記；尚未取得選擇，故契約保持原狀，不能宣稱此項已驗收。下一個最小動作是依使用者決定補齊這一項及相關測試；尚未接入畫面。

## CommandSequence 必填契約修正（2026-10-06，Type A）

- 本輪依使用者明確決策解決上段待確認項目：SubmitLimitOrderCommand、CancelOrderCommand、OrderCommandResult 的建構式都必須傳入正數 long CommandSequence；沒有舊版相容建構式、預設值或自動序號。CommandSequence 關聯呼叫端命令，與轉接層發布順序 EventSequence 分開；OrderReport 保持原狀。
- Expected Files：`TradingPractice.Core/Integration/OrderCommands.cs`、`TradingPractice.Wpf/Integration/MarketReplayLabOfflineTradingEnvironment.cs`、`TradingPractice.Tests/OfflineTradingContractTests.cs`、`TradingPractice.Tests/MarketReplayLabOfflineTradingEnvironmentTests.cs`、本紀錄。既有 csproj 已列入全部檔案，本輪不需修改。兩邊 master 與所有前階段未提交工作均保留。
- 唯讀 Explorer 確認全部建構位置及轉接層七個命令結果分支。測試先行 RED：先更新呼叫與斷言，Tests 建置 exit 1，CS1061／CS1729／CS1503 直接來自舊契約缺少 CommandSequence 屬性、必要參數及對應建構式，尚未執行測試；確認原因後才修改正式契約及轉接層。
- 最小實作：共用正數驗證拒絕 0／負數並標示 commandSequence 參數；所有成功、送單拒絕、取消拒絕及重複取消 no-op 都回傳該次輸入值。沒有跨命令單調性、唯一性、去重、持久化或排序限制。
- 測試新增 3 個並更新既有案例：非正序號（含 long.MinValue）、必要且唯讀參數／無相容建構式／OrderReport 無命令序號、重複與非遞增命令序號不控制事件順序。各結果分支用常數核對；首要真實 CSV 案例送單結果=1、取消結果=2，Accepted／Fill／Cancelled EventSequence 仍為 1／2／3，最終原始 10、成交 4、取消 6、未成交 6、有效剩餘 0，第二筆行情仍不再成交。
- GREEN／完整驗證：`.\verify.cmd` 直接以 cmd.exe 執行，Debug／Any CPU 全方案建置 0 warnings、0 errors，87/87 MSTest PASS、FINAL PASS、exit 0。VS2019 MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`：0 warnings、0 errors、exit 0；VSTest 執行 Release 測試 DLL 搭配既有 MSTest 2.1.2 adapter：87/87 PASS、exit 0，包含實際 MRL Release 組件。
- 保全：MarketReplayLab 的 HEAD、status、git diff --binary、cached diff 與全部 63 個受追蹤檔案 SHA-256 均與任務開始完全相同。TradingPractice `git diff --check` 與未追蹤檔案行尾空白檢查通過；起訖雜湊比對確認僅上述五檔變更。本輪不提交、不推送、不切換分支；沒有修改 ViewModel、XAML、Order、語系資源或數量語意。
- 已知缺口：本輪要求已完成；仍未接入 TradingPractice 畫面。下一個最小任務是另行定義並測試一筆 OrderReport 到畫面資料快照的映射，本輪不提前實作。

## Order 離線回報狀態投影（2026-10-06，Type A）

- 學習目標：以 OrderReport 更新可通知的模型快照，分開算術未成交與有效剩餘，並防止錯誤身分或過期回報造成部分更新。兩邊維持 master；保留所有前階段未提交變更，不暫存、提交、推送或切換分支。
- Expected Files：`TradingPractice.Core/Models/Order.cs`、新增 `TradingPractice.Tests/OrderReportProjectionTests.cs`、Tests csproj 的 Compile 項目、既有 `MainWindowViewModelTests.cs` 與 `OrderValidatorTests.cs` 的必要 long 相容調整，以及本紀錄。沒有修改 ViewModel、XAML、轉接層、契約、語系資源或 MarketReplayLab。
- 唯讀 Explorer 確認現有 object initializer 與 public setter 相容需求，以及舊取消／送出測試要求最後一個通知為 Status。Order.Quantity 擴為 long；兩份舊測試僅改一個區域變數型別及三個數量常數，ViewModel 的既有 int 輸入可隱式指派，不擴大輸入流程。
- RED：先加入七個模型測試及 Compile 項目，VS2019 MSBuild 建置 Tests exit 1；CS1061 指向尚不存在的投影欄位／TryApplyReport，long 測試值亦無法指派至原 int Quantity。確認為缺少本輪功能的預期編譯失敗後才實作，沒有破壞產品製造失敗。
- 模型新增 invariant `TP-{OrderId}`、核心 ID、long 成交／取消／未成交／有效剩餘、最後成交價與 UTC 時間、最後事件序號。初始 Pending 有效剩餘為 0；算術未成交永遠是 Quantity 減 FilledQuantity。首次回報只接受 Accepted／Rejected，且本機狀態須為 Pending 或保留相容的 Submitted；未接受的 Fill 或本機已取消後的回報不會建立核心身分。後續核對同一核心 ID、Ordinal 客戶 ID、原始量及嚴格增加的 EventSequence。
- TryApplyReport 先驗證全部條件，再完成所有欄位更新，最後才發布有變更屬性的 PropertyChanged；任一通知觀察者都讀到完整快照。非成交回報保留先前最後成交資訊；null、錯誤 ID／數量、重複／過期序號不修改任何資料或發布通知。本機 Pending 取消固定原始 10、成交 0、取消 10、未成交 10、有效剩餘 0，事件序號維持 0；TrySubmit 保留既有本機狀態變更，不偽裝成核心接受。
- GREEN：新增模型測試 7/7 PASS，包含完整 Accepted 1 → Fill 2 → Cancelled 3、原始 10／成交 4／取消 6／未成交 6／有效剩餘 0、最後成交 100 與固定 UTC 時間、每個通知當下的完整快照、錯誤回報零通知、文化無關 ID、超過 int 範圍數量與本機取消。預期值使用固定常數。
- 完整驗證：`.\verify.cmd` 直接由 cmd.exe 執行，VS2019 MSBuild／VSTest，Debug／Any CPU 全方案建置 0 warnings、0 errors，94/94 Tests PASS、FINAL PASS、exit 0。MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`：0 warnings、0 errors、exit 0；VSTest 執行 Release DLL 搭配既有 MSTest 2.1.2 adapter：94/94 PASS、exit 0。
- 保全：MarketReplayLab 前後 HEAD、status、git diff --binary、cached diff 及全部 63 個受追蹤檔案 SHA-256 完全一致；只更新被忽略的建置產物。TradingPractice `git diff --check` 通過，既有改動保持；本輪限於上述六檔。
- 邊界與下一個最小任務：本輪是同步模型投影，沒有 UI 執行緒切換、session 重設或 GUI 整合；既有 OrderId／Quantity／Status 的 public setter 仍保留供舊流程使用。下一個小任務可在明確授權後，將單一 OrderReported 依 ClientOrderId 路由至對應 Order，測試通知訂閱與解除，不提前改動畫面。

## ViewModel 離線環境注入與 UI dispatch（2026-10-06，Type A）

- 目標：區分命令結果與核心委託狀態，使用 fake environment／dispatcher 驗證 Pending → Accepted → Partial Fill → Cancelled；不接入真實視窗、不新增播放操作。兩個 repository 仍為 master，保留全部既有未提交工作；不暫存、提交、推送或切换分支。
- Expected Files：`TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs`、新增 `TradingPractice.Wpf/ViewModels/IUiDispatcher.cs`、新增 `TradingPractice.Tests/OfflineTradingViewModelTests.cs`、Wpf／Tests csproj 的 Compile 項目，以及本紀錄。Core 契約、Order、MarketReplayLab adapter、XAML、code-behind 與語系資源均未修改。
- 唯讀 Explorer 確認現有建構式／RelayCommand.Execute 的防禦需求及同步回報重入風險。契約沒有 CancelRejected 回報種類；取消拒絕原本由 OrderCommandResult.IsAccepted=false 表達且不發布回報。因此沿用該結果解除取消中標記，不把它錯誤映射為 Rejected 委託，亦不擴充契約或 adapter。Cancelled 回報仍經 TryApplyReport 套用後才取消生效。
- RED：先新增八個 fake 測試及 Compile 項目，VS2019 MSBuild Tests build exit 1，CS0246 指向尚不存在的 IUiDispatcher；檢查為本輪缺少注入邊界的預期編譯失敗，再開始產品實作。
- 新增 `(IOfflineTradingEnvironment, IUiDispatcher)` 建構式，保留原無參數及 simulator／timer 建構式的本機流程。注入模式以 Ordinal 集合追蹤各委託的送出／取消中狀態；送單不呼叫 TrySubmit，外部取消不先改狀態。各次外部命令使用 ViewModel 實例從 1 起的 checked long 序號，成功／拒絕均消耗，與回報序號分離；Pending 本機取消不消耗外部序號。
- IUiDispatcher.Post 明定 FIFO、始終排隊而非 inline；WPF 實作使用建構時明確提供的 UI Dispatcher.BeginInvoke，沒有背景執行緒或 Core WPF 參考。注入模式的送出／取消與回報處理同走此佇列，處理時再次驗證 CanExecute；回報來源執行緒不讀 UI 集合。以 Ordinal ClientOrderId 找 Order，再 TryApplyReport，成功才解除對應等待狀態及重新通知 Send／Cancel。
- 命令成功本身不解除等待回報；拒絕結果的處理排在該命令已發布的回報之後，不覆寫 Order。生命週期／參數例外顯示原訊息並解除等待，不自動重試。Dispose 解除回報與 timer 訂閱、停止 timer；已排隊的離線動作另檢查 disposed，不再修改 Order。建構、一般 Binding／CanExecute 呼叫及 Dispose 仍由 UI 擁有者負責在 UI 執行緒操作。
- 測試：先取得新增八題 8/8 GREEN，再補生命周期錯誤回復測試並加強取消拒絕的部分成交斷言。最終九題覆蓋完整命令欄位／序號 1、2；回報序號 1、2、3；最終原始 10／成交 4／取消 6／未成交 6／有效 0；無回報時維持 Pending／PartiallyFilled；重複與終態操作防護；錯誤／未知／過期回報不釋放等待；UI queue 執行前不變、通知位於 dispatch 中；同步回報不重入；選取變更／集合移除；各實例重設命令序號及解除訂閱。取消拒絕保留成交 4、未成交 6、有效 6，且可再次請求，沒有假造 CancelRejected 事件。
- 完整驗證：`.\verify.cmd` 直接經 cmd.exe 執行，Debug／Any CPU 全方案建置 0 warnings、0 errors，103/103 MSTest PASS、FINAL PASS、exit 0。VS2019 MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`：0 warnings、0 errors、exit 0；VSTest 執行 Release DLL 搭配既有 MSTest 2.1.2 adapter：103/103 PASS、exit 0。既有 94 題全部保留通過。
- 保全：git diff --check 通過；MarketReplayLab 前後 HEAD／branch／status／binary diff／cached diff 與全部 63 個受追蹤檔案 SHA-256 完全一致。TradingPractice 本輪只有上述六檔，既有契約、模型及轉接層工作保持不變。
- 剩餘限制：尚未在 composition root 注入 adapter，沒有 GUI／真實 Dispatcher 訊息迴圈整合驗證，也沒有 replay 載入／開始／推進命令。取消拒絕只支援現有同步結果契約，無不存在的 CancelRejected report。下一個獨立小任務可先以真實 adapter 加可控 dispatcher 驗證 ViewModel 的一筆端到端案例，再另行決定畫面注入與生命週期；本輪不提前實作。

## ViewModel 離線重播生命週期（2026-10-06，Type A）

- 目標：在注入模式支援 Load → 建立／送單 → Accepted → Start → 手動 Advance，並維持原本本機模式。Expected Files 僅 `TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs`、`TradingPractice.Tests/OfflineTradingViewModelTests.cs`、本紀錄；重用既有測試檔與 fake，不新增檔案、套件或 csproj 項目。兩邊 master 與全部既有未提交變更均保留。
- 唯讀 Explorer 確認 Load／Start 都為 void，不能從回傳值取得初始時間；ReplayAdvanceResult 才提供可為 null 的 VirtualTimeUtc 與 IsCompleted。Start 不消耗 tick，第一步 Advance(Zero) 才能保留成交 4 後取消的窗口；不推算或補入真實系統時間。
- RED：先新增生命週期測試、擴充 fake Load／Start／Advance，並為既有九個離線交易測試補上載入前置步驟。VS2019 MSBuild Tests build exit 1，CS1061 均指向尚不存在的 Replay 屬性／命令；确认為功能缺少的編譯 RED 後再實作，沒有放寬舊交易斷言。
- ViewModel 增加可繫結的 CSV 路徑、double 毫秒數、載入／開始／完成旗標、虛擬時間、重播錯誤及三個命令。無 environment 時三命令禁用且直接 Execute 也無作用；有 environment 時所有新輸入更新、命令、回報與相關通知皆透過既有 IUiDispatcher。Orders.CollectionChanged 亦排隊重新詢問命令，Dispose 解除訂閱。
- Load 要求非空白路徑、Orders 為空且沒有未完成命令；成功後才開放 Send。Start 要求已載入、尚未開始、無送單／取消等待中，且至少一筆有核心 ID／已套用事件的 Submitted，避免本機 TrySubmit 被當成 Accepted。Start 後（含 Completed）禁止新送單。Advance 僅在開始且未完成時可用，毫秒必須非負、有限且可由 TimeSpan.FromMilliseconds 表示；允許 0，拒絕負值、NaN、Infinity 與溢位。
- 環境呼叫成功後才一次更新生命週期快照；Advance 另將進度更新排在該次委託回報之後，busy 維持至進度完成，避免先顯示 Completed 卻尚未套用成交。Load／Start／Advance 例外保留最近成功的狀態與時間、釋放 busy，以 ReplayErrorMessage 及既有 StatusMessage 顯示錯誤，不自動重試；下一次成功清除錯誤。Load 失敗也不把先前已成功載入的狀態抹掉。
- 測試先取得相關 16/16 PASS，再補集合／Dispose 通知及進度通知先後驗證。最終新增五個測試方法、八個執行案例（含四組不合法毫秒）；完整 fake 情境使用實際 ViewModel SubmitCommand 建立委託，再以 0／1000 毫秒推進，明確斷言傳入 Zero／一秒、回報序號 1／2／3、命令序號 1／2，以及原始 10／成交 4／取消 6／未成交 6／有效 0。既有九個離線交易測試與全部本機測試維持通過。
- 完整驗證：`.\verify.cmd` 直接由 cmd.exe 執行，Debug／Any CPU、VS2019 MSBuild／VSTest，全方案建置 0 warnings、0 errors，111/111 Tests PASS、FINAL PASS、exit 0。MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`：0 warnings、0 errors、exit 0；VSTest 執行 Release DLL 搭配既有 MSTest 2.1.2 adapter：111/111 PASS、exit 0。
- 保全：git diff --check 通過；MarketReplayLab 的 HEAD、branch、status、binary diff、cached diff 與全部 63 個受追蹤檔案 SHA-256 與開始時完全一致。TradingPractice 本輪只有上述三檔；沒有修改契約、Order、dispatcher、adapter、XAML、MainWindow.xaml.cs 或語系資源，亦未暫存、提交、推送或切換分支。
- 邊界：本輪驗證的是 fake environment 下的 ViewModel 控制，未驗證真實視窗或真實 adapter 的端到端操作；不提供檔案選擇器／自動播放。例外處理只保證 ViewModel 不先行寫入成功進度，既有契約並未保證任意核心實作 Advance 拋錯前無副作用；已發布的有效委託回報仍為權威，不宣稱可回滾核心。下一個小任務可用真實 adapter 與兩筆固定 CSV 驗證同一組 Load／Send／Start／Advance／Cancel ViewModel 命令，仍先不改畫面。

## 首要離線重播 WPF 畫面整合（2026-10-06，Type A）

- 目標：以真實 adapter、固定兩筆 CSV 與視窗 Dispatcher 完成載入 → 草稿 → 接受 → 開始 → 成交 4 → 取消 6 → 後續不再成交。兩邊維持 master，保留所有前階段未提交工作；不暫存、提交、推送或切換分支。
- Expected Files：MainWindow.xaml、MainWindow.xaml.cs、三份 Resources/Strings.*.xaml、ViewModels/MainWindowViewModel.cs（僅錯誤文字資源化）、Wpf csproj、新增 Wpf/Samples/partial-fill-cancel.csv、Tests csproj、新增 Tests/OfflineReplayEndToEndTests.cs、Tests/LocalizationTests.cs，以及本紀錄，共 12 檔。沿用既有 IUiDispatcher／DispatcherUiDispatcher，不修改 adapter、Core 契約、Order 或 MarketReplayLab。
- 唯讀 Explorer 確認最新建構式、預設模擬行情依賴、Dispose、FIFO dispatch 與實際重播路徑。RED：先加入端到端測試與草稿顯示文字斷言，Tests Debug 建置成功，兩個目標測試均失敗：缺少輸出目錄範例，以及 Add Draft 仍為 Submit Order。確認缺少本輪功能後才實作。
- 視窗初始化明確建立 MarketReplayLabOfflineTradingEnvironment 與包裝當前視窗 Dispatcher 的 DispatcherUiDispatcher，注入 ViewModel 並設定輸出目錄 Samples 路徑；關閉時 Dispose ViewModel，解除回報與模擬 timer 訂閱。既有模擬行情服務／timer 建構行為保留，沒有新增 service locator、背景執行緒或套件。
- 新增 UTF-8 CSV，傳統 Wpf csproj 使用 Content／PreserveNewest；透過既有專案參考也部署到 Tests 輸出，無須重複資料檔。Debug／Release 的 Wpf 與 Tests 四份輸出檔 SHA-256 都與來源一致。
- XAML 新增載入、開始、手動毫秒推進、唯讀生命週期旗標、UTC 虛擬時間及錯誤訊息；委託表呈現識別碼、原始／成交／取消／未成交／有效剩餘、最後成交價／時間及狀態，使用水平捲動。欄位標題放在有資源繼承的 TextBlock，三語切換會更新。新增草稿只修改既有按鈕文案，沒有改命令行為。新增 22 個三語資源並將 ViewModel 的 missing-progress 訊息資源化；原有 Submitted 翻譯保持相容。
- 中間驗證：首次產品編譯因 MainWindow.xaml.cs 的 Path 與既有 System.Windows.Shapes.Path 衝突（CS0104）失敗，檢查後改為 System.IO.Path.Combine。該次失敗後誤執行的測試使用舊 DLL（9 通過、2 失敗），不視為新程式驗證；修正並重新成功建置後，相關多語系與端到端測試 14/14 PASS。
- 端到端測試使用實際部署 CSV → adapter → factory → session → matcher → cancel，再由 ViewModel 命令與可控 FIFO dispatcher 投影。觀察用 decorator 只記錄並轉送真實命令／結果，不模擬成交。固定斷言命令序號 1／2、Accepted／Fill／Cancelled 回報序號 1／2／3、第一筆成交 4@100、取消 6、兩次各處理一筆 tick 且總回報維持三筆；最終原始 10／成交 4／取消 6／未成交 6／有效 0，虛擬時間 2026-09-14 01:30:01 UTC、Completed 且禁止繼續推進。
- 實際視覺 smoke check：啟動 Debug WPF 視窗，由畫面載入預設 CSV、輸入 AAPL Buy 100×10、新增／選取草稿、送出、開始、推進 0、取消、推進 1000。觀察到 Submitted → Partially Filled → Cancelled、最終 10／4／6／6／0、最後成交價 100、虛擬時間 01:30:01 與 Completed；英文、繁中、日文離線區域及委託欄位均檢視正常，測試後關閉視窗。既有模擬行情表標題切換語系仍維持英文，屬未修改區域的既有問題，本輪未擴大修正；不同 DPI／較小螢幕未全面驗證。
- 完整驗證：直接由 cmd.exe 執行 `.\verify.cmd`，VS2019 MSBuild／VSTest，Debug／Any CPU 全方案 0 warnings、0 errors，115/115 PASS、FINAL PASS、exit 0。MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`：0 warnings、0 errors、exit 0；VSTest 執行 Release DLL 搭配既有 MSTest 2.1.2 adapter：115/115 PASS、exit 0。
- 保全：git diff --check 通過；MarketReplayLab 的 HEAD、branch、status、binary diff、cached diff 與全部 63 個受追蹤檔案 SHA-256 完全不變，只有被忽略的建置產物可能更新。TradingPractice 起訖雜湊比對僅上述 12 檔變更，無刪除，既有 Core／adapter／模型投影／fake 測試等工作保留。
- 邊界：仍限播放前送單、手動載入與推進；不提供檔案選擇器、自動播放或真實市場服務，也不將模擬結果宣稱為真實成交。下一個獨立小任務可修正並測試既有模擬行情 DataGrid 標題的執行期語系切換，不改撮合或重播功能。

## TP-03：純 Core 教學情境與獨立進度（2026-10-12，Type A）

- 目標：把情境定義、教學進度與畫面呈現分開。直接續作已授權小任務，保留 dirty master／HEAD `444a866cf18435d8a3c5f4b1a26044505f950206`，不啟動 bounded batch，不暫存、提交、切換或推送。
- Expected Files：新增 `TradingPractice.Core/Integration/TutorialScenarioDefinition.cs`、`TutorialSession.cs`、`TradingPractice.Tests/TutorialSessionTests.cs`；更新 Core／Tests csproj 的 Compile 與本紀錄。MarketReplayLab 只更新 `RESUME_ACCEPTANCE.md`，不改其產品、測試或學習紀錄。
- 唯讀 trading_explorer 已確認正式 validator、Order 投影、同步 adapter 回報、ViewModel dispatcher 及 Advance 邊界。開始前完整 Debug verify 基線 115/115 通過。前回合 `01a12c0b-f752-7272-8acd-2df477324546` 僅新增測試且被提醒回報中斷，不視為功能完成；本回合保留並續作。
- RED：先修正新測試對 instance OrderValidator 的兩個誤用（不能當作缺功能證據）；再次 Debug build exit 1，只剩尚未建立 TutorialSession／TutorialScenarioDefinition／TutorialStepKind 的 CS0246／CS0103。確認為缺功能的編譯 RED 後才新增產品類別。初步五項測試 GREEN，補兩項保護測試後完整套件 122/122。
- 不可變 definitions 定義有效草稿、送單接受與固定 AAPL Buy 100×10 部分成交取消三情境；只保存穩定 ID、未來資源 key、步驟及情境目標，不複製交易驗證／撮合規則。唯讀集合不可增刪；key 尚未加入三語資源，UI 接線留下一步。
- TutorialSession 觀察正式 OrderValidationError 與實際新增草稿、命令結果、已成功套用 OrderReport 的 Order，以及實際 ReplayAdvanceResult。命令成功不完成 Accepted 步驟；Rejected 保留診斷而不假裝接受。CommandSequence 與 EventSequence 各自判重、不互相比較；同步回報先於命令回傳仍可保存結果。
- 每次進度發布為不可變 TutorialProgress，不持有可變 Order。ID 使用 Ordinal，核對草稿身分／數量／價格、核心 ID、投影數量及事件序號；未套用、錯誤身分、重複／舊序號、錯誤步驟或逆序時間不更新進度。Restart 清空證據並產生新 generation；呼叫端必須在訂閱／排隊時捕捉 generation，不可在回呼送達時改用新 token。
- 真實部署 CSV → adapter → factory/session/matcher/cancel → VM 命令與排隊 dispatcher 測試逐步驗證 Accepted、成交 4@100、取消 6，再處理下一筆 tick 才完成：原始10、成交4、取消6、未成交6、有效0，回報共3筆、序號1/2/3，命令序號1/2。取消本身、舊 Advance 或零 tick 推進不能完成最後一步；要求後續真實 Advance 已處理資料且 Completed、虛擬時間較晚、沒有新回報。
- 七項新增測試另涵蓋正式價格驗證錯誤修正、實際未載入拒絕／新代重試、實際 duplicate-ID 拒絕、相同 TP-1/序號重用時舊代四種輸入隔離、不可變快照／集合、錯誤 Core ID／數量／大小寫／先取消後成交亂序，以及獨立命令序號7與回報序號2。負向契約 DTO 為明確測試輸入；正向成交預期使用固定常數，不從 matcher 反算。
- 最新完整驗證：直接 cmd.exe 執行 `.\verify.cmd`（Debug／Any CPU、VS2019 MSBuild/VSTest）122/122、FINAL PASS、exit 0；Release 使用 MSBuild `TradingPractice.sln /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false /nologo /v:minimal /consoleloggerparameters:Summary`，0 warnings／0 errors；VSTest Release DLL 搭配既有 MSTest 2.1.2 adapter，122/122、exit 0。兩庫 git diff --check 通過；既有 LF/CRLF 提醒不是編譯器警告。
- 保全：本輪 TP 僅上述六檔；MRL HEAD／branch／status／tracked binary diff／index 完全不變，全部 tracked/untracked 非 ignored 檔案雜湊除驗收清單外一致（原基線168檔）。未修改 WPF、Order、adapter、語系、履歷或 AgentSessionTracker。
- 限制與下一步：本輪完成 Core 基礎，沒有 GUI 操作驗收。observer 必須由宿主序列呼叫，於每份回報成功投影後、下一份投影前觀察；不是可回溯事件匯流排。固定單單情境的「後續無成交」只證明指定 fixture，不能外推任意多單／未來行情。Core Restart 不重建環境或解除訂閱；拒絕後換草稿由新 generation 重新開始。下一個最小任務是在共同 VM 命令／回報入口加入型別化觀測與 restart 生命週期測試；文字解析錯誤、教學/一般模式、固定說明區、停用原因與三語 UI 隨後分步完成，不解析本地化 StatusMessage 充當結果。

## TP-03／04：教學 ViewModel 觀測接線（2026-10-12，Type A）

- 接續 Core 完成回合 `01a12c14-c2a0-7190-b769-696d5799e629`，不重做 Core。開工可用用量剩餘82%，依使用者最新低於40%才停止新工作的門檻；兩庫 dirty master 與全部既有工作保留。不是 bounded batch launcher，不提交、暫存、推送或切換分支。
- Expected Files：`TradingPractice.Wpf/ViewModels/MainWindowViewModel.cs`、新增 `TradingPractice.Tests/TeachingViewModelTests.cs`、Tests csproj、本紀錄；MRL僅 `RESUME_ACCEPTANCE.md`。已重讀 AGENTS、基線／計畫／最新紀錄，以及唯讀學習指南／履歷；不修改履歷或 AgentSessionTracker。
- 唯讀 trading_explorer 確認不需修改 Core／adapter。基線 Debug verify 122/122；先加七項接線測試，Debug build exit1／CS1061 指出 SelectedScenario、TeachingProgress、TeachingEnabled、RestartTeachingScenarioCommand、AvailableScenarios 尚不存在，確認缺功能 RED 後再實作。相關7/7 GREEN，再補兩項語言／模式保持及通知中restart保護測試，最終9項新增。
- ViewModel 提供唯讀情境列表、可為null的 SelectedScenario、唯讀 TeachingProgress、TeachingEnabled 與 RestartTeachingScenarioCommand。預設不選情境且關閉呈現；選擇情境後即持續觀察，TeachingEnabled只改顯示意圖。重選同一情境不重設；切換不同情境建立新 session，選null停止教學，不動交易。
- 共用 SubmitOrder 正式 validator 失敗時傳原 enum，實際 Orders.Add 成功後傳實際 Pending Order；未重複驗證或解析 StatusMessage。數字格式錯誤／空白前置檢查仍沿既有錯誤文字，本輪不偽造 OrderValidationError。原有本機 TrySubmit 不算離線 Accepted，因此本機模式可完成草稿情境，後續交易情境需要環境回報。
- Send／Cancel／Replay命令在入隊前捕捉generation；排隊命令執行期間同步發出的回報沿用該generation。OrderReported在入隊前捕捉token；成功TryApplyReport後立刻觀察，再處理下一份回報。原命令結果在回報之後排隊觀察；成功不代替Accepted，失敗沿原流程解除等待。Advance使用真實ReplayAdvanceResult，在本次回報投影後觀察，不只看完成旗標。
- 注入模式的教學屬性、進度及命令通知全部經既有IUiDispatcher；local模式沿既有UI呼叫慣例。Restart只清教學證據並換generation，不清Orders、pending flags、輸入、選取、命令序號或重載環境；舊callback仍可完成合法交易投影，但不能污染新教學。Dispose後不再通知，事件訂閱解除。
- 測試：三情境正式入口、命令成功待Accepted、Rejected不完成、隱藏期間推進、模式／中日語言切換及重選同情境保持狀態、教學restart保留交易且丟棄舊草稿／回報／命令結果／Advance、不同情境與Dispose隔離、重複／錯ID／未套用report不通知，以及Order通知內要求restart。真實部署CSV→adapter→VM自動教學，沒有手動feed observer；固定10／4／6／6／0，命令1/2、回報1/2/3，第二筆真正處理後才完成，虚擬時間01:30:01。
- 完整驗證：直接cmd.exe `.\verify.cmd` Debug／Any CPU，131/131、FINAL PASS、exit0，0 warnings／0 errors；VS2019 MSBuild Release全方案（/m:1 /nr:false /p:UseSharedCompilation=false）0 warnings／0 errors；VSTest Release搭配既有MSTest2.1.2 adapter，131/131、exit0。兩庫git diff --check通過。唯讀Explorer再核對代次捕捉、投影先後與交易隔離，未發現窄範圍缺陷；未冒稱額外重跑測試。
- 保全：本輪TP僅上述四檔；Core、adapter、XAML、三語資源及其他檔案雜湊不變。MRL除驗收清單外全部tracked/untracked非ignored檔案雜湊不變，HEAD／branch／status／tracked diff／index一致；沒有修改產品規則。
- 限制：本輪不建立畫面控件、不做GUI驗收；依既有同步單呼叫者與FIFO dispatcher，不支援未定義的並行事件。這個Restart是教學觀察重設，不是學習指南所建議的「重建整個交易練習」；Core註解要求新replay時也重設generation，但此UI命令不宣稱重播已開始的新市場。播放已開始後重新完成固定練習仍需另行設計完整工作階段重開。下一個小任務為三語固定教學區與模式／情境選擇呈現；格式錯誤與停用原因、完整練習重開及實際GUI證據仍需逐项完成。
