# TradingPractice 架構說明

## 1. Solution 與 project 責任

| Project | 責任 | 主要內容 |
|---|---|---|
| `TradingPractice.Core` | 語言與 UI 無關的資料及商業規則 | `Order`、`SubmitOrderRequest`、`MarketQuote`、`OrderValidator`、`SimulatedMarketDataService` |
| `TradingPractice.Wpf` | 畫面、Binding、ViewModel、Command、localization 與 UI timer 協調 | `MainWindow`、`MainWindowViewModel`、`RelayCommand`、`LocalizationManager`、`LocalizedDisplayConverter` |
| `TradingPractice.Tests` | Core 與 WPF 可測行為的 MSTest | `OrderValidatorTests`、`MainWindowViewModelTests`、`LocalizationTests`、`MarketDataTests` |

實際 project reference 方向如下：

- `TradingPractice.Core` 不參考其他 project。
- `TradingPractice.Wpf` → `TradingPractice.Core`。
- `TradingPractice.Tests` → `TradingPractice.Core` 與 `TradingPractice.Wpf`。

Core 不依賴 WPF，因此狀態轉換與價格計算可以在沒有視窗、Dispatcher 或 XAML 的情況下測試。

## 2. MVVM 分工

- **Model**：`Order` 保存委託資料，並由 `TrySubmit()`／`TryCancel()`保護合法狀態轉換；`MarketQuote` 保存行情值並通知屬性變更。
- **View**：`MainWindow.xaml` 只宣告控制項、Binding、DynamicResource 與 converter，不包含交易規則。
- **ViewModel**：`MainWindowViewModel` 接收輸入、建立 request、呼叫 validator、維護 `Orders`／`MarketQuotes`，並協調命令、語言與 timer。

`MainWindow.xaml.cs` 的建構式只建立 `MainWindowViewModel` 並設定 `DataContext`；商業邏輯沒有放進 code-behind。檔案仍保留一個未使用的 `_orders` 欄位，屬於既有清理項目，不參與目前資料流。

## 3. 核心類別角色

### Order

- `Status` 真正改變時發出 `PropertyChanged`，讓 DataGrid 更新同一個物件。
- `TrySubmit()` 只允許 `Pending` → `Submitted`。
- `TryCancel()` 只允許 `Pending` → `Cancelled`。

其他 `OrderStatus` enum 值目前沒有產品流程；呼叫這兩個方法時會安全回傳 `false` 並保留原狀態。

### OrderValidator

`OrderValidator.Validate()` 對 `SubmitOrderRequest` 依 Symbol → Price → Quantity → Side 檢查，一次回傳第一個 `OrderValidationError`。ViewModel 先處理字串解析，再呼叫 validator；錯誤訊息由 WPF resource key 顯示，Core 不保存翻譯文字。

### MainWindowViewModel

- 暴露輸入屬性、`Orders`、`SelectedOrder`、`MarketQuotes` 與畫面 Commands。
- `SubmitCommand` 建立 Pending 訂單；`SendOrderCommand`／`CancelCommand` 呼叫選取訂單的 Core 方法。
- `StartSimulationCommand`／`StopSimulationCommand` 控制單一 timer，tick 時委派模擬服務更新行情。

### RelayCommand

`RelayCommand` 將 `Action` 與可選的 `Func<bool>` 包成 WPF `ICommand`。`CanExecute()` 回報目前能否執行；`RaiseCanExecuteChanged()` 發出重新詢問通知，本身不直接修改 Button。

## 4. 三種 UI 通知的差異

| 機制 | 通知什麼 | 本專案用途 |
|---|---|---|
| `PropertyChanged` | 同一個物件的某個屬性值改變 | 輸入、StatusMessage、`Order.Status`、行情價格與時間 |
| `ObservableCollection` | 集合新增、移除或順序改變 | 新增委託；保存三個行情物件 |
| `CanExecuteChanged` | 請 WPF 重新呼叫 Command 的 `CanExecute()` | 選取、送出、取消及模擬 Start／Stop 後更新按鈕狀態 |

`ObservableCollection` 不會自動通知集合內物件的欄位改變，所以 `Order` 與 `MarketQuote` 仍需要 `PropertyChanged`。

## 5. 訂單建立、送出與取消流程

```mermaid
sequenceDiagram
    actor User
    participant View as MainWindow
    participant VM as MainWindowViewModel
    participant Validator as OrderValidator
    participant Order
    participant Orders as ObservableCollection

    User->>View: 輸入並按 Submit Order
    View->>VM: SubmitCommand.Execute()
    VM->>Validator: Validate(request)
    Validator-->>VM: 第一個錯誤或 None
    alt 驗證成功
        VM->>Orders: Add(Pending Order)
        Orders-->>View: CollectionChanged
    else 驗證失敗
        VM-->>View: 本地化 StatusMessage
    end

    User->>View: 選取 Pending 後按 Send 或 Cancel
    View->>VM: SendOrderCommand / CancelCommand
    VM->>Order: TrySubmit() / TryCancel()
    Order-->>View: PropertyChanged(Status)
    VM-->>View: CanExecuteChanged
```

ViewModel 會防禦性檢查選取項目，但是否能轉換狀態仍由 `Order` 決定，避免 UI 與 Core 各維護一套規則。

## 6. Localization 資料流

1. `App.xaml` 先載入英文 `ResourceDictionary`，所以每次啟動預設為 `en-US`。
2. `SelectedCulture` 改變時，ViewModel 呼叫 `LocalizationManager.ChangeCulture()`；manager 只替換語言 override dictionary，保留其他 application resources。
3. XAML 固定文字使用 `DynamicResource`，字典替換後立即更新。
4. `OrderSide`、`OrderStatus` 與語言名稱透過 `LocalizedDisplayConverter` 對應集中 resource key，不改變 enum 儲存值。
5. ViewModel 保存 StatusMessage 的 key 與參數；切換語言後可用目前字典重建訊息。缺少或空白翻譯時由 `LocalizationManager` fallback 到英文，再找不到才回傳 key。

Core 不參考 resource 或 `CultureInfo`，避免驗證與狀態轉換受到顯示語言影響。

## 7. 模擬行情資料流

- `SimulatedMarketDataService.CreateInitialQuotes()` 建立 2330、2317、2454 三個 `MarketQuote`。
- `MainWindowViewModel` 持有一個 `ISimulationTimer`；正式執行使用包裝 `DispatcherTimer` 的 adapter，測試則注入 fake timer。
- 每次 tick 由 service 對前一價格套用正負 0.5% 以內的 random walk，更新同一個 quote；Change 與 ChangePercent 相對初始價格。

```mermaid
sequenceDiagram
    actor User
    participant VM as MainWindowViewModel
    participant Timer as DispatcherSimulationTimer
    participant Service as SimulatedMarketDataService
    participant Quote as MarketQuote
    participant Grid as Market DataGrid

    User->>VM: StartSimulationCommand
    VM->>Timer: Start()
    loop 每一秒（直到 Stop）
        Timer->>VM: Tick
        VM->>Service: UpdateQuotes(MarketQuotes)
        loop 每個既有 quote
            Service->>Quote: ApplyUpdate(...)
            Quote-->>Grid: PropertyChanged
        end
    end
    User->>VM: StopSimulationCommand
    VM->>Timer: Stop()
```

timer 在 ViewModel 建立後預設停止，Start 的執行狀態會阻止第二次啟動；Stop 後的 tick 也有防禦性檢查。

## 8. 為什麼商業規則留在 Core

- WPF、命令或未來其他介面都能重用相同的驗證與狀態轉換。
- Core 測試不需要啟動 UI，失敗原因較集中且執行快速。
- 翻譯、按鈕狀態與畫面配置不會改變訂單規則或 enum 值。

ViewModel 負責協調：它可以決定何時呼叫 Core、如何顯示結果，但不複製 `Pending` 能否送出或取消的判斷。

## 9. 測試策略與可測試性

- `OrderValidatorTests` 驗證正常、邊界、錯誤優先順序，以及 `Order.TrySubmit()`／`TryCancel()` 的狀態契約。
- `MainWindowViewModelTests` 直接測命令、輸入、集合、選取、狀態通知、語言切換與模擬啟停，不依賴實際 Button 點擊。
- `LocalizationTests` 比對三份字典的 49 個 key、代表性翻譯、fallback 與切換行為。
- `MarketDataTests` 注入固定亂數與時鐘，驗證價格界線、計算、物件參考及通知；ViewModel 測試注入 fake timer，因此不等待真實一秒。

目前完整驗證共有 66 個測試案例；XAML 排版、實際 timer 節奏及多語長字串不屬於單元測試範圍。使用者已人工確認執行期間多語切換與模擬行情主要 GUI 流程 PASS；不同 DPI、視窗大小與螢幕尺寸仍沒有自動化視覺矩陣。

## 10. 現有限制與下一步

- 資料只存在記憶體，沒有 repository、資料庫或重啟保存。
- 模擬行情不代表市場資料，沒有 provider 切換、網路狀態或重連策略。
- 訂單沒有真實送單、成交、拒絕、持倉或損益流程。
- `MainWindowViewModel` 已同時協調多項 UI 功能；功能繼續成長時，可逐步拆出專用 ViewModel 或 application service，但應先有明確需求與測試保護。
- `MainWindow.xaml.cs` 的未使用 `_orders` 欄位可在獨立的純重構任務中移除，避免與功能變更混在一起。
- 合理的下一步是先定義行情 provider 邊界及 fallback 規則，再考慮真實 API；或先建立可控制的成交／拒絕模擬，完成訂單生命週期練習。
