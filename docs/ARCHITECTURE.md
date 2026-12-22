# TradingPractice 架構說明

本文件對應現行版本（**206 / 206 MSTest**，Debug | Any CPU，0 warnings）。

## 1. Solution 分層與相依方向

```mermaid
flowchart LR
    Core["TradingPractice.Core<br/>純領域模型・規則・教學狀態機"]
    Wpf["TradingPractice.Wpf<br/>MVVM ViewModel・XAML・多語・整合適配器"]
    Mrl["MarketReplayLab<br/>Core & Infrastructure (Sibling Repo)"]
    Tests["TradingPractice.Tests<br/>MSTest 單元與整合測試"]

    Wpf --> Core
    Wpf --> Mrl
    Tests --> Core
    Tests --> Wpf
```

- **`TradingPractice.Core`**：完全不參考 WPF 或 `MarketReplayLab`，集中定義核心契約與純規則：
  - `Models/Order.cs`、`OrderValidationError.cs`、`OrderValidator.cs`、`Order.TryApplyReport(...)`（依實際回報投影 `Submitted`、`PartiallyFilled`、`Filled`、`Cancelled`、`Rejected` 等狀態與成交／取消量）
  - `Integration/IOfflineTradingEnvironment.cs`、`OrderCommands.cs`、`OrderReport.cs`、`ReplayAdvanceResult.cs`
  - `Integration/TutorialScenarioDefinition.cs`、`TutorialSession.cs`、`PracticeAttempt.cs`（三種教學情境定義、步驟推進規則、不可變進度與世代隔離）
- **`TradingPractice.Wpf`**：
  - `ViewModels/MainWindowViewModel.cs`、`IUiDispatcher.cs`：管理委託輸入、驗證錯誤訊息、教學／一般模式切換、固定練習重啟（`RestartPracticeCommand`）、三語切換（`zh-TW` / `en-US` / `ja-JP`）與停用原因提示。
  - `Integration/MarketReplayLabOfflineTradingEnvironment.cs`：實作 `IOfflineTradingEnvironment`，將外部回放／撮合引擎的 tick 與執行回報轉換為 `TradingPractice.Core` 的 `OrderReport`。
  - `MainWindow.xaml` / `MainWindow.xaml.cs`：薄 View 層，負責資料繫結、資源字典切換，並於 `OnClosed` 確實釋放 ViewModel／計時器與訂閱（`Dispose`）。
- **`TradingPractice.Tests`**：覆蓋核心驗證、回報投影、教學狀態機、世代隔離、離線端對端回放（10 → 4 → 取消 6）、多語切換狀態保留與局部 WPF 視覺樹回歸測試（共 206 項）。

## 2. 關鍵工程不變量

1. **回報驅動而非 UI 假設**：送單後必須等待真實 `Accepted` / `Fill` / `Cancelled` 回報，不以命令呼叫本身直接宣稱成交或通過教學步驟。
2. **世代隔離（Generation Isolation）**：執行完整重新練習時遞增工作階段世代；前一個工作階段尚未處理完畢的排隊通知、舊回報或取消回呼會被直接丟棄，且若重載失敗則完整保留既有狀態。
3. **跨語言與模式無損切換**：切換語言（`zh-TW` / `en-US` / `ja-JP`）或切換教學／一般模式時，不清除未送出草稿、現行委託清單與重播進度。
4. **純離線模擬邊界**：不連接真實券商、交易所或即時行情服務；內建樣本位於 `TradingPractice.Wpf/Samples/partial-fill-cancel.csv`。
