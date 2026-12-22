# TradingPractice

![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4) ![WPF / MVVM](https://img.shields.io/badge/WPF-MVVM-2563EB) ![Tests](https://img.shields.io/badge/Tests-206%20passing-16A34A) ![Build](https://img.shields.io/badge/Build-0%20warnings-16A34A) ![Localization](https://img.shields.io/badge/Localization-zh--TW%20%7C%20en--US%20%7C%20ja--JP-7C3AED)

以 C#、.NET Framework 4.8 與 Windows Presentation Foundation（WPF，Windows 桌面介面框架）實作的離線交易練習程式。介面採 Model–View–ViewModel（MVVM，分離資料、畫面與互動狀態）設計。專案也記錄測試先行、完整驗證、唯讀審查與人工驗收的 AI Agent 協作過程。

## 實際畫面 · Real WPF UI

以下畫面由編譯後的 `MainWindow` 與真正的 `MainWindowViewModel`，載入隨附的 `partial-fill-cancel.csv` 後擷取。AAPL 委託為 10 股、成交 4 股、取消 6 股；右側是固定教學引導面板。

![繁體中文互動教學與離線重播完成畫面](docs/assets/demo-zh-tutorial.png)

執行期間切換語言，保留同一筆委託、教學進度與重播結果：

| English · en-US | 日本語 · ja-JP |
|---|---|
| ![English UI with preserved replay state](docs/assets/demo-i18n-en.png) | ![Japanese UI with preserved replay state](docs/assets/demo-i18n-ja.png) |

## 已實作功能

- **委託輸入與驗證**：檢查商品代碼、價格、數量與買賣方向；委託清單顯示狀態、原始量、累計成交量、取消量及待成交量。
- **離線重播整合**：使用隨附 CSV 行情與 MarketReplayLab 離線環境，執行載入、開始、推進、成交回報及取消流程。固定範例呈現 **10 → 成交 4 → 取消 6**，有效剩餘量為 0。
- **三種互動教學情境**：有效草稿、送出委託、部分成交後取消。右側引導區顯示目標、進度、結果、錯誤與下一步；固定練習會自動載入樣本並推進行情。
- **完整練習重啟與隔離**：重新練習會重設該次交易與教學狀態，舊回報及佇列通知不能污染新一輪；完成後可選擇下一情境開始。
- **執行期間三語切換**：繁體中文 `zh-TW`、英文 `en-US`、日文 `ja-JP`；切換時保留現有委託、重播與教學狀態。
- **明確的離線邊界**：行情與交易皆為模擬，不連接券商、交易所或即時行情服務。

## 架構與資料流

```mermaid
flowchart LR
    S[Samples<br/>partial-fill-cancel.csv] --> I[MarketReplayLab Integration<br/>離線行情與交易環境]
    I --> V[TradingPractice.Wpf<br/>MainWindowViewModel]
    C[TradingPractice.Core<br/>模型・委託驗證・教學規則] <--> V
    V --> UI[MainWindow<br/>WPF Binding / Commands]
    UI --> V
    V --> I
    T[TradingPractice.Tests<br/>MSTest] --> C
    T --> V
```

`Core` 不參考 WPF；`Wpf` 負責 Binding、命令與畫面狀態；`Tests` 驗證核心規則及 ViewModel 行為。Solution 以 Visual Studio 2019、C#、.NET Framework 4.8 與 MSTest 2.1.2 建置。

## AI Agent 協作工程流程

```mermaid
flowchart LR
    A[Goal & Guardrails<br/>目標、範圍、限制] --> B[RED Test<br/>先確認失敗原因]
    B --> C[Minimal GREEN<br/>最小實作]
    C --> D[verify.cmd<br/>完整 Build + Tests]
    D --> E[Read-Only Reviewer<br/>唯讀檢查 diff]
    E --> F[Human Acceptance<br/>人工驗收]
```

這是功能開發時採用的測試驅動開發（TDD）流程；文件與展示素材任務依 Type D 執行完整驗證與差異檢查。Agent 依任務護欄限制可改檔案與 Git 操作，Reviewer 只讀取與檢查，最後由人決定是否接受。

### 開發演進

以下里程碑依 [學習紀錄](docs/LEARNING_LOG.md) 的當時驗證結果整理；測試數是各階段的總數。

| 階段 | 主要成果 | 當時測試 |
|---|---|---:|
| 初始 Validator | 基本委託驗證與測試流程 | 4 / 4 |
| 桌面 MVP | 委託輸入、清單、模擬行情與多語介面 | 66 / 66 |
| 離線練習 | CSV 重播、部分成交、互動教學、完整重啟 | 148 / 148 |
| 目前版本 | 固定情境練習、狀態隔離與更多 UI／生命週期回歸測試 | 206 / 206 |

## 建置與驗證

在 Windows 安裝 Visual Studio 2019 Professional 與 .NET Framework 4.8 後，還原 Solution 的 NuGet 套件，於專案根目錄執行：

```bat
verify.cmd
```

`verify.cmd` 使用 MSBuild 建置 `Debug | Any CPU` 完整 Solution，成功後由 VSTest 執行 MSTest。實跑結果：**BUILD PASS、0 warnings、0 errors、206 / 206 Tests PASS、FINAL PASS、exit code 0**。

也可在 Visual Studio 2019 開啟 `TradingPractice.sln`，將 `TradingPractice.Wpf` 設為啟動專案後執行。更多設計背景見 [架構文件](docs/ARCHITECTURE.md) 與 [面試導覽](docs/INTERVIEW_GUIDE.md)。

## English Summary

TradingPractice is an offline .NET Framework 4.8 WPF trading practice app. It includes validated order entry, CSV market replay, a real 10-share order that fills 4 shares and cancels 6, three interactive tutorial scenarios, full practice restart with session isolation, and runtime Traditional Chinese, English, and Japanese localization. The repository documents an AI Agent workflow with failing tests, minimal fixes, full verification, read-only review, and human acceptance. It does not connect to live trading services.
