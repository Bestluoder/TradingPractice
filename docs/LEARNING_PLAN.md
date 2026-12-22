# 五天學習計畫

以現有 VS2019／.NET Framework 4.8／WPF／MSTest 專案為基礎。下列為計畫，並非已完成的功能。每天拆成多個小任務，一次只做一項；核心邏輯先讓學習者嘗試，完成後建置、測試並更新學習紀錄。

| 天數 | 主題 | 小任務順序 | 完成條件 |
|---|---|---|---|
| Day 1 | Git、Harness、驗證規則、MSTest、第一個 TDD 循環 | 建立 Git 與教學規則；審查基線並另行授權首次提交；理解 OrderValidator；補足一個邊界測試；選定一個尚未實作的行為進行 TDD | 能解釋工作目錄、暫存區、commit；能說明 AAA；有可觀察的紅燈→綠燈→重構紀錄 |
| Day 2 | MVVM、Binding、DataContext、INotifyPropertyChanged | 追蹤輸入到 ViewModel 的路徑；理解 SetProperty；練習一個屬性更新與畫面通知 | 能解釋雙向繫結與 UpdateSourceTrigger，並說明屬性通知何時觸發 |
| Day 3 | ICommand、RelayCommand、ObservableCollection、訂單操作 | 追蹤送出命令；理解 CanExecuteChanged；觀察集合新增；由學習者選定一項小型訂單操作 | 能解釋命令可執行條件、集合通知與項目屬性通知的差別；選定操作有驗證 |
| Day 4 | 訂單狀態流轉、架構整理、錯誤處理、測試擴充 | 先定義一條合法與一條非法狀態轉換；先測試再實作；檢查商業邏輯分層；補充錯誤案例 | Core 維持不依賴 WPF；所選狀態轉換及拒絕條件有測試 |
| Day 5 | 完整驗證、README、專案講解、C# 模擬面試 | 完整建置及全部測試；人工操作清單；經授權建立 README；練習架構與程式碼講解；模擬面試 | 記錄實際驗證範圍與限制；能自行說明功能、資料流、測試與已知缺口 |

## Day 1 下一個最小任務候選

先由學習者說明 GetValidationMessage 的 switch 應如何處理價格與數量錯誤，再依當次授權選定一個分支實作。若要進行第一個 TDD 循環，先討論如何從可測試入口觀察缺少的行為及所需參考，不能直接擴大專案範圍。

新增純空白商品代碼測試可能立即通過，因現有驗證器已使用 IsNullOrWhiteSpace；這是補充回歸測試，不能宣稱完成紅燈階段。不得為製造紅燈故意破壞既有正確邏輯。
