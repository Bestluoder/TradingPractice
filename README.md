# TradingPractice

以 C#、WPF 與 MVVM 建立的交易程式面試練習專案：在記憶體中建立、送出與取消委託，支援執行期間多語系切換及離線模擬行情。

## English Summary

TradingPractice is a .NET Framework 4.8 WPF learning project for practicing trading application design and AI-assisted software development. It supports in-memory order entry and validation, explicit Pending-to-Submitted or Pending-to-Cancelled transitions, runtime English/Traditional Chinese/Japanese localization, and clearly labelled offline simulated market quotes. It does not connect to a broker, exchange, or live market-data service.

## 專案目的

- 作為第一個以 AI Agent 協作開發的 C#／WPF 練習專案，練習把需求、產品規則與授權界線寫清楚後再實作。
- 準備交易程式開發面試，聚焦 C#、WPF、MVVM、命令、狀態轉換、測試與 Git 工作流程。
- 透過 RED／GREEN、完整驗證及獨立 Reviewer，保留可解釋、可重現的開發證據。

## 已完成功能

- 建立委託：輸入 Symbol、Price、Quantity 與 Side，成功後建立 `Pending` 訂單並加入記憶體中的清單。
- 輸入驗證：依 Symbol → Price → Quantity → Side 的順序，一次回傳第一個錯誤；價格及數量必須為正數。
- 訂單操作：選取 `Pending` 訂單後，可用 **Send Selected** 轉為 `Submitted`，或用 **Cancel Selected** 轉為 `Cancelled`。
- 即時畫面通知：DataGrid 會在訂單狀態實際改變後立即更新；命令可執行狀態也會重新判斷。
- 執行期間語言切換：支援 English（`en-US`）、繁體中文（`zh-TW`）與日本語（`ja-JP`），不需重新啟動程式。
- 離線模擬行情：顯示 2330、2317、2454 三筆固定商品，提供 **Start Simulation**／**Stop Simulation**；每秒更新原有行情物件，並明確標示為模擬資料。

## 技術與 Solution 結構

| 項目 | 使用技術 |
|---|---|
| 語言與 UI | C#、WPF |
| 執行環境 | .NET Framework 4.8 |
| 架構 | MVVM |
| 測試 | MSTest 2.1.2 |
| 開發與版本控制 | Visual Studio 2019、Git |

Solution 包含三個 project：

- `TradingPractice.Core`：Order、MarketQuote、驗證規則與離線行情計算，不參考 WPF。
- `TradingPractice.Wpf`：MainWindow、MainWindowViewModel、Binding、Command、多語系與 DispatcherTimer 協調；參考 Core。
- `TradingPractice.Tests`：測試 Core 與 WPF ViewModel／localization；參考 Core 與 Wpf。

更完整的責任與資料流請參考 [架構說明](docs/ARCHITECTURE.md)，Demo 與面試回答請參考 [面試指南](docs/INTERVIEW_GUIDE.md)。

## 使用 Visual Studio 2019

前置需求：Visual Studio 2019 與 .NET Framework 4.8 開發工具。Repository 不提交 `packages/` 目錄，因此 fresh clone 必須先還原 NuGet packages。

1. 以 Visual Studio 2019 開啟 `TradingPractice.sln`。
2. 在 Solution Explorer 對 Solution 按右鍵，選擇 **Restore NuGet Packages**，確認 MSTest framework 與 adapter 已還原。
3. 將 `TradingPractice.Wpf` 設為 Startup Project。
4. 選擇 `Debug`／`Any CPU`，執行 **Build Solution**。
5. 按 `F5` 啟動 WPF 應用程式。

## 完整驗證

在 repository 根目錄執行：

```bat
verify.cmd
```

`verify.cmd` 使用 Visual Studio 2019 Professional 的 MSBuild 先建置 `Debug`／`Any CPU` Solution，成功後再用 VSTest 執行 MSTest。它不負責還原 NuGet packages；fresh clone 應先完成上述還原步驟，否則缺少 test adapter 時會安全失敗。最後一次可信結果：

- BUILD PASS
- 0 warnings、0 errors
- 66/66 Tests PASS
- FINAL PASS，process exit code 0

此外，執行期間三語切換與模擬行情的主要 GUI 流程已由人工操作確認 PASS。

## 操作流程

1. 輸入 Symbol、Price、Quantity，並選擇 Buy 或 Sell。
2. 按 **Submit Order** 建立 `Pending` 訂單；輸入無效時查看第一個驗證訊息。
3. 在訂單 DataGrid 選取 `Pending` 訂單，再按 **Send Selected** 或 **Cancel Selected**。
4. 在 Simulated Market 區域按 **Start Simulation** 開始每秒更新，按 **Stop Simulation** 停止。
5. 使用右上角語言選單切換 English、繁體中文或日本語；目前資料與狀態會保留。

## 訂單狀態轉換

第一版只實作兩條由 `Pending` 出發的狀態轉換。`PartiallyFilled`、`Filled`、`Rejected` 已有 enum 值，但沒有對應的轉換流程。

```mermaid
stateDiagram-v2
    [*] --> Pending: 建立委託
    Pending --> Submitted: Send Selected / TrySubmit()
    Pending --> Cancelled: Cancel Selected / TryCancel()
```

## 模擬行情資料流

```mermaid
flowchart LR
    Start[Start Simulation] --> Timer[DispatcherTimer 每秒 tick]
    Timer --> VM[MainWindowViewModel]
    VM --> Service[SimulatedMarketDataService]
    Service --> Quote[更新既有 MarketQuote]
    Quote --> Notify[PropertyChanged]
    Notify --> Grid[Market DataGrid]
    Stop[Stop Simulation] -. 停止 tick .-> Timer
```

模擬價格以每次不超過前一價格正負 0.5% 的小幅變動產生；Change 與 ChangePercent 都相對該次模擬的初始價格。這些數值不是市場報價或投資建議。

## AI Agent 協作方式

1. 人類定義 Goal、產品規則、Non-goals、Expected Files 與 Git／安全界線。
2. Agent 在獨立 branch 依任務類型工作：新增行為使用真實 RED 測試，實作最小修正後取得 GREEN。
3. 執行相關測試、`verify.cmd` 與 `git diff --check`，再由唯讀 Reviewer 檢查完整 diff。
4. 人類確認結果後才建立或合併 commit；合併採用可追蹤的 fast-forward 流程，不自動 push。

AI Agent 提供實作與檢查能力，但需求決策、授權界線、風險接受與最終合併仍由人類負責。

## 已知限制

- 行情完全是離線模擬資料，沒有連接券商、交易所或真實行情來源，也不構成投資建議。
- 訂單、行情與語言選擇都沒有持久化；重新啟動後資料會重設，語言回到英文。
- 沒有登入、帳戶、真實送單、真實成交、持倉、損益或訂單歷史。

## Future Work

- 抽換成真實行情 provider，並在網路失敗時明確切換至模擬行情。
- 加入可控制的成交、部分成交與拒絕模擬。
- 加入持倉、損益與訂單歷史，同時保留 Core 與 WPF 的分層。

## Screenshots

Repository 目前沒有可確認的真實畫面截圖，因此本文件不放置圖片或占位連結。未來可由使用者實際啟動程式後，各加入一張 English、繁體中文與日本語畫面截圖。
