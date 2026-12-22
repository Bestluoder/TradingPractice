# PROJECT BASELINE

## 來源與範圍

依 Day 1 盤點時實際讀取的 solution、project、C#、XAML、packages.config、本機 VS 安裝資訊與 build/test 輸出建立。工作目錄為 D:\Code\TradingPractice。盤點未修改原始碼、未安裝套件、未連網。

## 確認資訊

- Solution：TradingPractice.sln；記錄 Visual Studio Version 16。
- 本機：Visual Studio Professional 2019 16.11.59。
- 語言：C#；UI：WPF；三個 project 均為 .NET Framework 4.8。
- MSTest.TestFramework 與 MSTest.TestAdapter 均為 2.1.2，使用 packages.config，本機 packages 已存在。

| Project | AssemblyName | RootNamespace | Project References |
|---|---|---|---|
| TradingPractice.Core | TradingPractice.Core | TradingPractice.Core | 無 |
| TradingPractice.Wpf | TradingPractice.Wpf | TradingPractice.Wpf | Core |
| TradingPractice.Tests | TradingPractice.Tests | TradingPractice.Tests | Core |

Wpf 是唯一 WinExe，App.xaml 的 StartupUri 指向 MainWindow.xaml；MainWindow 建構式將 DataContext 設為 MainWindowViewModel。未確認 Visual Studio 個人設定選定的啟始專案。

## 主要結構與責任

- Core/Models：Order、OrderSide、OrderStatus、SubmitOrderRequest。
- Core/Validation：OrderValidator 與 OrderValidationError，負責商品代碼必填、價格與數量大於零；null 請求拋出 ArgumentNullException。
- Wpf：App、MainWindow、ViewModels/ViewModelBase、ViewModels/MainWindowViewModel、Commands/RelayCommand。
- Tests：OrderValidatorTests，直接測試 Core 驗證器。

## 現有功能與完成程度

- 商品代碼、買賣方向、價格、數量輸入，以及唯讀委託 DataGrid。
- 商品代碼去除前後空白並轉成大寫；價格及數量先解析再驗證。
- 成功建立委託後加入記憶體 ObservableCollection，帶有流水號、建立時間及 Pending 狀態。
- 清除只清空價格及數量；必填輸入空白時停用送出按鈕。
- 已具備 MVVM 的 Binding、INotifyPropertyChanged、ICommand 與集合通知。
- 尚無實際下單、資料儲存、成交模擬、取消委託或狀態流轉。其他狀態只有列舉定義。

## Build 與 Test 基線

- MSBuild 16.11.6：完整 solution 的 Debug／Any CPU 建置成功，結束碼 0，輸出未見警告或錯誤。
- VSTest 16.11.0：4 個測試全部通過，結束碼 0。
- 測試情境：合法請求、空字串商品代碼、零價格、零數量。
- 測試目前只涵蓋 OrderValidator，沒有 ViewModel 或 UI 測試。
- 未驗證 Release、x86、x64，也未執行 GUI 操作驗證。
- 輸出路徑：各專案 bin\AnyCPU\Debug。

本機工具路徑：

```text
C:\Program Files (x86)\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe
C:\Program Files (x86)\Microsoft Visual Studio\2019\Professional\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe
```

## 已知問題

- MainWindowViewModel.GetValidationMessage 尚缺 PriceMustBePositive 與 QuantityMustBePositive 訊息分支，目前會顯示未知驗證錯誤。
- 尚缺 null 請求、null／純空白商品代碼、負價格、負數量及錯誤優先順序測試。
- 部分測試 TODO 已有對應實作，但註解未更新；純空白商品代碼 TODO 尚未完成。
- MainWindow.xaml.cs 存在未使用的 _orders。
- Order 沒有屬性變更通知，未來狀態更新需考慮 UI 通知。

## 錯字與 Git

- 排除 .git、.vs、bin、obj、packages 後，不分大小寫搜尋檔案內容及路徑，未發現 TradingParctice。
- Day 1 盤點時不是 Git repository。
- Day 1-1 已依授權執行 git init；尚未執行 git add 或 git commit，因此尚無可回復的首次提交。建立首次提交前須由學習者審查。
