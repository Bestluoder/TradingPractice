# TradingPractice

![C#](https://img.shields.io/badge/C%23-512BD4?style=flat-square&logo=dotnet&logoColor=white) ![.NET Framework 4.8](https://img.shields.io/badge/.NET_Framework-4.8-512BD4?style=flat-square) ![WPF / MVVM](https://img.shields.io/badge/WPF-MVVM-0078D4?style=flat-square) ![Tests](https://img.shields.io/badge/MSTest-206_Passing-16A34A?style=flat-square) ![Build](https://img.shields.io/badge/Build-0_Warnings-16A34A?style=flat-square) ![Localization](https://img.shields.io/badge/i18n-zh--TW%20%7C%20en--US%20%7C%20ja--JP-7C3AED?style=flat-square) ![License](https://img.shields.io/badge/License-MIT-475569?style=flat-square)

以 C#、.NET Framework 4.8 與 WPF / MVVM 實作的離線交易練習桌面應用。將委託檢核規則轉為三種可驗證的互動教學情境，整合 [MarketReplayLab](https://github.com/Bestluoder/MarketReplayLab) 的離線回放與撮合核心，**直接依據實際委託回報檢核練習結果**，並支援執行期繁中／英／日三語即時切換與完整練習重啟隔離。

> **離線邊界說明**：行情與撮合皆為本機模擬資料，不連接任何券商、交易所或即時行情服務。

## 核心工程設計亮點

- **依委託回報檢核練習進度**：教學狀態機不靠按鈕點擊硬編碼過關，而是根據真實驗證結果與已套用的委託回報（`Accepted`、`Fill`、`Cancelled`）與行情推進證據計算完成狀態。
- **外部回放引擎邊界隔離**：透過 `IOfflineTradingEnvironment` 介面將 [MarketReplayLab](https://github.com/Bestluoder/MarketReplayLab) 的回放與撮合引擎隔開；`TradingPractice.Core` 維持 UI-free 且不依賴 WPF 或基礎設施層。
- **重啟世代隔離與過期回報防禦**：完整重新練習會建立全新交易工作階段與世代編號（generation），舊工作階段排隊中的回報、重複或過期事件無法污染新一輪狀態；僅在重載成功時才清空現行狀態。
- **執行期三語切換保留狀態**：`zh-TW`、`en-US`、`ja-JP` 透過動態資源即時切換，不中斷現行委託清單、教學進度與回放結果。

---

## 實際畫面（Real WPF UI）

以下畫面皆由編譯後的 `MainWindow` 與真實 `MainWindowViewModel` 載入隨附樣本 `TradingPractice.Wpf/Samples/partial-fill-cancel.csv` 實機擷取。

### 1. 繁體中文互動教學與離線回放完成（10 股 → 成交 4 股 → 取消 6 股）

右側固定教學引導面板顯示目標、步驟進度（`5/5`）、結果、錯誤與下一步；左側委託清單即時反映原始量 10、累計成交 4、取消 6 與有效剩餘 0。

![繁體中文互動教學與離線回放完成畫面](docs/assets/demo-zh-tutorial.png)

### 2. 執行期三語切換（保留同一筆委託、教學進度與回放狀態）

| English · `en-US` | 日本語 · `ja-JP` |
| :---: | :---: |
| ![English UI with preserved replay state](docs/assets/demo-i18n-en.png) | ![Japanese UI with preserved replay state](docs/assets/demo-i18n-ja.png) |

---

## 已實作功能

- **委託輸入與規則驗證**：依 `Symbol → Price → Quantity → Side` 順序回傳第一個明確錯誤；清單完整呈現狀態、原始量、累計成交量、取消量與待成交量。
- **離線回放與撮合整合**：串接 [MarketReplayLab](https://github.com/Bestluoder/MarketReplayLab) 執行 CSV 載入、推進、部分成交回報與剩餘量取消（內建 `10 → 4 → 取消 6 → 後續不成交` 端對端情境）。
- **三種互動教學情境與一般模式**：支援有效草稿、送出委託、部分成交後取消三種引導情境，並可在教學／一般模式間自由切換而不遺失操作狀態。
- **完整練習重啟與下一情境切換**：完成後可選擇下一情境或重新開始，確保前後輪狀態完全隔離。

---

## 架構與資料流

```mermaid
flowchart LR
    S["Samples<br/>partial-fill-cancel.csv"] --> I["MarketReplayLab Integration<br/>IOfflineTradingEnvironment"]
    I --> V["TradingPractice.Wpf<br/>MainWindowViewModel"]
    C["TradingPractice.Core<br/>Order · Validator · TutorialSession"] <--> V
    V <--> UI["MainWindow<br/>WPF Binding / Commands / i18n"]
    V --> I
    T["TradingPractice.Tests<br/>MSTest (206 tests)"] --> C
    T --> V
```

詳細層級責任與生命週期說明見 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

---

## AI-Agent 協作工程流程

```mermaid
flowchart LR
    S1["1. 規格與護欄<br/>目標 · 非目標 · 寫入範圍"] --> S2["2. TDD 實作與驗證<br/>RED 測試 → 最小 GREEN → verify.cmd"] --> S3["3. 審查與驗收<br/>唯讀 Diff 審查 · 實機確認"]
```

### 開發演進

| 階段 | 主要里程碑 | 該階段驗證測試數 |
| :--- | :--- | :---: |
| 初始 Validator | 建立委託契約、驗證規則與基礎測試管線 | `4 / 4` |
| 桌面 MVP | 委託操作、狀態通知、模擬行情與執行期三語切換 | `66 / 66` |
| 離線互動練習 | 整合 CSV 離線回放、部分成交／取消、三情境教學與完整重啟 | `148 / 148` |
| 目前版本 | 固定情境練習生命週期、世代隔離與完整 UI／回歸覆蓋 | **`206 / 206`** |

---

## 建置前提與驗證方式

### 1. 兄弟倉庫目錄結構（必要前提）

`TradingPractice.Wpf.csproj` 直接以相對路徑參考同層目錄的 `MarketReplayLab`（`..\..\MarketReplayLab\src\...`），因此從 GitHub 全新 clone 時，請將兩個倉庫放在同一父目錄下：

```text
workspace/
├── TradingPractice/       # https://github.com/Bestluoder/TradingPractice
└── MarketReplayLab/       # https://github.com/Bestluoder/MarketReplayLab
```

```powershell
git clone https://github.com/Bestluoder/MarketReplayLab.git
git clone https://github.com/Bestluoder/TradingPractice.git
```

### 2. 環境需求與套件還原

- Windows + **Visual Studio 2019**（含 `.NET Framework 4.8` 開發工具）
- 專案不提交 `packages/`，首次建置前請先還原 NuGet 套件：
  - 於 Visual Studio 開啟 `TradingPractice.sln` → 對 Solution 按右鍵執行 **Restore NuGet Packages**（或執行 `nuget restore TradingPractice.sln`）

### 3. 建置與執行驗證

- **Visual Studio 執行**：將 `TradingPractice.Wpf` 設為啟動專案，選擇 `Debug | Any CPU` 建置並啟動。
- **一鍵命令列驗證**（`verify.cmd` 預設路徑為 Visual Studio 2019 Professional；若使用 Community／Enterprise 版本，請直接以 Visual Studio Test Explorer 或對應 MSBuild / VSTest 執行）：

```bat
verify.cmd
```

最新實跑驗證（2026-12-22，Debug | Any CPU）：**`BUILD PASS`、0 warnings、0 errors、`206 / 206 Tests PASS`、`FINAL PASS`（exit code 0）**。

---

## English Summary

**TradingPractice** is an offline .NET Framework 4.8 WPF / MVVM trading practice application. It turns order validation and execution rules into three interactive tutorial scenarios backed by [MarketReplayLab](https://github.com/Bestluoder/MarketReplayLab)'s offline replay and matching core, grading progress strictly against applied execution reports (e.g., 10-share order → 4 filled → 6 cancelled). It enforces session-generation isolation on full practice restart and supports live `zh-TW` / `en-US` / `ja-JP` localization while preserving state. Verified at **206 / 206 MSTest passing (0 warnings)**.

---

**Portfolio Navigation:** [← Bestluoder Profile](https://github.com/Bestluoder) · **TradingPractice** · [MarketReplayLab →](https://github.com/Bestluoder/MarketReplayLab) · [AgentSessionTracker →](https://github.com/Bestluoder/AgentSessionTracker) · [License (MIT)](LICENSE)
