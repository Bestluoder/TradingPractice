# TradingPractice 面試指南

本文件協助使用者用自己的話介紹專案。面試時應能親自指出程式入口、說明設計取捨及回答追問，不要只說「這是 AI 寫的」。

## 1. 30 秒專案介紹

TradingPractice 是我用 C#、WPF、.NET Framework 4.8 與 MVVM 開發的交易程式練習專案。它可以在記憶體中建立 Pending 委託，驗證 Symbol、Price、Quantity 與 Side，並把選取的 Pending 訂單送出成 Submitted 或取消成 Cancelled。介面支援英文、繁體中文、日文即時切換，也有明確標示的離線模擬行情。專案使用 MSTest、完整驗證與 Git 分支流程，目前有 66 個通過的測試案例。

## 2. 2 分鐘專案介紹

1. **目的**：這是我準備 C#／WPF 交易程式面試的第一個 AI Agent 協作專案，重點是把產品規則、架構界線與測試證據都留下來。
2. **架構**：Solution 分成 Core、Wpf、Tests。Core 放 `Order`、`OrderValidator`、`MarketQuote` 與行情模擬；Wpf 放 View、ViewModel、Command、localization 與 timer 協調；Tests 同時測 Core 和可獨立測試的 ViewModel。
3. **訂單流程**：ViewModel 解析輸入後呼叫 `OrderValidator`，成功就建立 Pending 訂單。`TrySubmit()` 與 `TryCancel()` 都在 `Order`，只有 Pending 可以轉換，UI 不複製商業規則。
4. **UI 更新**：集合新增由 `ObservableCollection` 通知；訂單或行情欄位改變由 `PropertyChanged` 通知；按鈕可執行狀態由 `CanExecuteChanged` 要求 WPF 重新判斷。
5. **可測試性**：行情 service 可注入亂數與時間，ViewModel 可注入 fake timer，所以測試不必等真實一秒，也不依賴隨機結果。
6. **品質控制**：新行為使用 RED／GREEN，回歸測試不製造假 RED；每次完整變更會執行 `verify.cmd`、diff-check、Reviewer，再由人類決定是否 fast-forward merge。

## 3. 5 分鐘完整介紹

### 第 0～1 分鐘：問題與範圍

- 專案模擬一個最小交易桌面工具，讓我練習訂單輸入、驗證、狀態流轉、行情顯示與 WPF 資料繫結。
- 第一版刻意不連接券商、交易所、資料庫或真實行情，避免把網路與帳戶問題混入基本架構學習。

### 第 1～2 分鐘：分層

- `TradingPractice.Core` 不參考 WPF。`Order` 保護狀態轉換，`OrderValidator` 依固定順序回傳第一個錯誤，行情 service 更新 `MarketQuote`。
- `TradingPractice.Wpf` 的 `MainWindowViewModel` 協調輸入、命令、集合、語言及 timer；XAML 只負責 Binding 與顯示。
- `TradingPractice.Tests` 參考 Core 與 Wpf，測試公開或可觀察行為。

### 第 2～3 分鐘：訂單與通知

- 建立訂單時先解析文字，再交給 validator；成功後加入 `ObservableCollection<Order>`。
- Send／Cancel 都先檢查選取狀態，再呼叫 `Order.TrySubmit()`／`TryCancel()`；合法性仍由 Model 最終決定。
- `Order.Status` 改變會發出 `PropertyChanged`，兩個命令也會發出 `CanExecuteChanged`，所以狀態與按鈕能同步更新。

### 第 3～4 分鐘：多語系與行情

- 三份 `ResourceDictionary` 具有相同的 49 個 key；`DynamicResource` 更新固定文字，converter 翻譯 enum 顯示，英文提供 fallback。
- 模擬行情使用三個固定商品。Core service 以小幅 random walk 更新既有 `MarketQuote`，ViewModel 用一個 `DispatcherTimer` 每秒協調更新。
- 亂數、時鐘和 timer 都可以在測試中替換，因此測試結果可重現，且不需要真正啟動視窗。

### 第 4～5 分鐘：工程流程與限制

- Type A 新行為先取得真實 RED，再做最小實作到 GREEN；Type B 則保護既有行為，允許第一次就 PASS。
- `verify.cmd` 統一執行完整 Solution 建置和 MSTest，最新結果為 BUILD PASS、0 warnings、0 errors、66/66 Tests PASS、FINAL PASS。
- AI Agent 協助讀碼、改碼、測試與審查；我負責定義需求、核准公開行為、檢查結果與決定合併。專案仍沒有真實送單、持久化或投資建議。

## 4. Demo 操作順序

1. 啟動程式，指出預設語言為 English，以及 Simulated Market 的免責文字。
2. 輸入無效資料，展示第一個驗證錯誤；再建立一筆合法的 Pending 訂單。
3. 選取 Pending 訂單，展示 Send 與 Cancel 可執行；送出後狀態立即成為 Submitted，兩個按鈕變為不可執行。
4. 再建立一筆 Pending 訂單並取消，確認狀態立即成為 Cancelled。
5. 啟動模擬行情，指出三個商品的價格、Change、ChangePercent 與 UpdatedAt 更新；停止後確認不再更新。
6. 在模擬執行時切換繁體中文及日文，確認文字立即切換，而且輸入、訂單、選取、狀態與行情不重設。

## 5. 常見追問與建議回答

### 為什麼使用 MVVM？

MVVM 把顯示、畫面狀態與商業規則分開。XAML 透過 Binding 連到 ViewModel，Order 與 Validator 留在 Core，因此多數行為不用啟動視窗就能測試。代價是會增加 Command、通知與資料流的概念，但本專案的狀態與測試需求值得這個成本。

### ObservableCollection 與 List 差在哪裡？

`List<T>` 只保存資料，不會在新增或移除時主動通知 WPF。`ObservableCollection<T>` 會發出集合變更通知，所以新增訂單會出現在 DataGrid；但項目內的 `Status` 或 `LastPrice` 改變，仍要由項目自己的 `PropertyChanged` 通知。

### PropertyChanged 與 CanExecuteChanged 差在哪裡？

`PropertyChanged` 表示某個資料屬性改了，例如 `Order.Status`。`CanExecuteChanged` 表示命令的可執行條件可能改了，請 WPF 再呼叫 `CanExecute()`；它不是「命令已執行」，也不直接設定 Button 的 `IsEnabled`。

### 為什麼狀態轉換放在 Order？

合法狀態轉換是訂單本身的規則，不應只靠某個按鈕是否可按。放在 `Order.TrySubmit()`／`TryCancel()` 後，即使測試或其他呼叫者直接執行，也只能從 Pending 轉換，ViewModel 不必複製規則。

### 如何測試 timer 與 random？

測試不啟動真正的 `DispatcherTimer`。ViewModel 接收 `ISimulationTimer`，測試使用 fake 主動觸發 tick；service 接收固定的亂數函式與時鐘，因此可以驗證每次變動不超過正負 0.5%、精確檢查最大負向邊界，並驗證 Change、ChangePercent 和 UpdatedAt。

### 為什麼使用 dependency injection？

正式程式需要真實亂數、系統時間與 WPF timer，但測試需要可控制結果。由建構式傳入這些依賴，可以替換外部變動來源，不必加入第三方 mocking 套件，也不必在測試中等待。

### 多語系如何即時更新？

英文 dictionary 在 `App.xaml` 中作為基礎；切換時 `LocalizationManager` 替換語言 override dictionary。固定文字使用 `DynamicResource`，enum 使用 converter；StatusMessage 保存 key 與參數，所以目前訊息也能重新翻譯。缺 key 時會 fallback 英文。

### 為什麼目前不用真實行情？

第一版先練習模型、通知、timer、命令與測試隔離。真實行情還需要 provider 契約、網路錯誤、重連、限流、授權與資料可信度設計；在規則未定義前直接串 API 會擴大風險。畫面也明確標示目前資料是模擬值。

### Type A 與 Type B 有何不同？

Type A 是新增或修正目前不存在的行為，應先用真實失敗測試證明缺口，再實作到 GREEN。Type B 是既有行為的回歸保護，新測試第一次就 PASS 是合理結果，不能故意破壞產品程式製造假 RED。

### AI Agent 寫錯時如何控制風險？

先限定 Expected Files、Non-goals、公開 API 與 Git 操作；修改在獨立 branch 完成。再用測試、完整 `verify.cmd`、`git diff --check` 和唯讀 Reviewer 檢查，最後由人類審查 commit 並決定是否 fast-forward merge。Agent 不應自行擴大需求或 push。

## 6. 我在專案中實際學到的 C#／WPF 主題

- class、property、enum、constructor、interface、event、delegate、泛型集合與例外處理。
- `INotifyPropertyChanged`、`ObservableCollection<T>`、`ICommand`、Binding、DataContext、converter 與 `ResourceDictionary`。
- 以建構式注入亂數、時鐘及 timer，讓非同步／時間相關協調可以用同步且可重現的單元測試驗證。
- 把輸入解析、產品驗證、狀態轉換與 UI 顯示拆成不同責任。
- MSTest 的 Arrange／Act／Assert、邊界值、等價類別、回歸測試及可觀察結果。
- Git branch、原子 commit、diff、Reviewer 與 fast-forward merge。

## 7. AI Agent 與人類的責任

| 人類負責 | AI Agent 協助 |
|---|---|
| 定義目標、產品規則、Non-goals 與授權界線 | 讀取 repository 並提出與證據一致的實作 |
| 決定公開 API、使用者體驗及可接受風險 | 依任務類型新增測試、做最小修改及整理文件 |
| 檢查實際畫面、理解程式並決定是否合併 | 執行自動測試、完整驗證、diff-check 與唯讀審查 |
| 保管憑證並決定外部系統連線 | 避免洩露秘密，不虛構未實作功能 |

這個專案不是「全自動完成」。需求與取捨來自人類，Agent 執行受界線限制的工作；人類仍需能親自解釋資料流、測試、失敗處理和架構選擇。

## 8. 誠實說明目前沒有的能力

- 沒有真實行情、券商或交易所連線。
- 沒有登入、帳戶、持久化、真實成交、持倉、損益或訂單歷史。
- 沒有投資建議；畫面價格只用於離線模擬與測試。

面試時可以把這些限制說成刻意控制第一版範圍，並說明若要擴充，會先定義 provider、錯誤處理、資料一致性與測試策略。
