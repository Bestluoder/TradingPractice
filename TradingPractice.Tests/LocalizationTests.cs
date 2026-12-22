using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.Converters;
using TradingPractice.Wpf.Localization;
using TradingPractice.Wpf.ViewModels;

namespace TradingPractice.Tests
{
    [TestClass]
    public class LocalizationTests
    {
        private static readonly string[] ExpectedResourceKeys =
        {
            "Button_CancelSelected",
            "Button_Clear",
            "Button_SendSelected",
            "Button_StartSimulation",
            "Button_StopSimulation",
            "Button_SubmitOrder",
            "Column_Change",
            "Column_ChangePercent",
            "Column_CreatedAt",
            "Column_LastPrice",
            "Column_OrderId",
            "Column_Price",
            "Column_Quantity",
            "Column_Side",
            "Column_Status",
            "Column_Symbol",
            "Column_UpdatedAt",
            "Enum_OrderSide_Buy",
            "Enum_OrderSide_Sell",
            "Enum_OrderStatus_Cancelled",
            "Enum_OrderStatus_Filled",
            "Enum_OrderStatus_PartiallyFilled",
            "Enum_OrderStatus_Pending",
            "Enum_OrderStatus_Rejected",
            "Enum_OrderStatus_Submitted",
            "Heading_OrderEntry",
            "Heading_OrderList",
            "Heading_SimulatedMarket",
            "Label_Language",
            "Label_Price",
            "Label_Quantity",
            "Label_Side",
            "Label_Symbol",
            "Language_en-US",
            "Language_ja-JP",
            "Language_zh-TW",
            "Status_OrderCancelled",
            "Status_OrderCreated",
            "Status_OrderSubmitted",
            "Status_PriceFormatInvalid",
            "Status_PriceMustBePositive",
            "Status_QuantityFormatInvalid",
            "Status_QuantityMustBePositive",
            "Status_Ready",
            "Status_SideInvalid",
            "Status_SymbolRequired",
            "Status_UnknownValidationError",
            "Text_SimulatedMarketDisclaimer",
            "WindowTitle"
        };

        [TestInitialize]
        public void TestInitialize()
        {
            LocalizationManager.Current.ChangeCulture("en-US");
        }

        [TestCleanup]
        public void TestCleanup()
        {
            LocalizationManager.Current.ChangeCulture("en-US");
        }

        [TestMethod]
        public void DefaultCulture_IsEnglishUnitedStates()
        {
            var manager = new LocalizationManager();

            Assert.AreEqual("en-US", manager.CurrentCulture.Name);
        }

        [DataTestMethod]
        [DataRow("en-US")]
        [DataRow("zh-TW")]
        [DataRow("ja-JP")]
        public void ResourceDictionary_HasCompleteExpectedKeySet(string cultureName)
        {
            string[] actualKeys = LocalizationManager.Current
                .GetResourceKeys(cultureName)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(ExpectedResourceKeys.Concat(new[]
            {
                "Heading_OfflineReplay",
                "Workspace_Practice", "Workspace_StartHere", "Workspace_Maintenance", "Workspace_MaintenanceHelp",
                "Workspace_Restart", "Workspace_RestartHelp", "Workspace_Details", "Workspace_Remaining",
                "Workspace_HintsHelp", "Workspace_AutoHelp", "Workspace_NextDraft", "Workspace_NextAccept",
                "Workspace_NextFill", "Workspace_NextCancel", "Workspace_NextAfterCancel", "Workspace_NextScenarioHelp",
                "Practice_FieldMismatch",
                "Practice_TaskMismatch",
                "Practice_Begin",
                "Practice_StatusGeneral",
                "Practice_StatusIndependent",
                "Practice_StatusGuided",
                "Practice_StatusIndependentComplete",
                "Practice_StatusGuidedComplete",
                "Practice_TaskParameters",
                "Practice_HintsHelp",
                "Practice_AutoHelp",
                "Practice_ActualOutcome",
                "Practice_NoVerifiedOutcome",
                "Practice_RetryOutcome",
                "Label_ReplayCsvPath",
                "Label_ReplayAdvanceMilliseconds",
                "Button_LoadReplay",
                "Button_StartReplay",
                "Button_AdvanceReplay",
                "Label_ReplayLoaded",
                "Label_ReplayStarted",
                "Label_ReplayCompleted",
                "Label_ReplayVirtualTime",
                "Label_ReplayError",
                "Column_ClientOrderId",
                "Column_CoreOrderId",
                "Column_OriginalQuantity",
                "Column_FilledQuantity",
                "Column_CancelledQuantity",
                "Column_UnfilledQuantity",
                "Column_ActiveRemainingQuantity",
                "Column_LastFillPrice",
                "Column_LastFillTimeUtc",
                "Text_ReplayHelp",
                "Error_ReplayProgressMissing",
                "Tutorial_ValidDraft",
                "Tutorial_SubmitOrder",
                "Tutorial_PartialFillCancel",
                "Teaching_Mode",
                "Teaching_Scenario",
                "Teaching_Restart",
                "Teaching_RestartHelp",
                "Teaching_Goal",
                "Teaching_Result",
                "Teaching_Error",
                "Teaching_Next",
                "Teaching_Disabled",
                "Teaching_SelectScenario",
                "Teaching_Progress",
                "Teaching_NextFixedDraft",
                "Teaching_Next_AwaitValidDraft",
                "Teaching_Next_AwaitAcceptance",
                "Teaching_Next_AwaitPartialFill",
                "Teaching_Next_AwaitCancellation",
                "Teaching_Next_AwaitPostCancellationTick",
                "Teaching_Next_Completed",
                "Teaching_NoError",
                "Teaching_CoreError",
                "Teaching_Report",
                "Teaching_Advance",
                "Teaching_CommandWaiting",
                "Teaching_CommandRejected",
                "Teaching_DraftCreated",
                "Teaching_NoOutcome",
                "Teaching_DisabledAction",
                "Teaching_Disposed",
                "Teaching_NoEnvironment",
                "Teaching_Busy",
                "Teaching_SelectOrder",
                "Teaching_InputRequired",
                "Teaching_ExistingOrders",
                "Teaching_PracticeActive",
                "Teaching_WaitReport",
                "Teaching_PathRequired",
                "Teaching_PendingOnly",
                "Teaching_LoadFirst",
                "Teaching_AlreadyStarted",
                "Teaching_CoreIdRequired",
                "Teaching_CancelState",
                "Teaching_AcceptedRequired",
                "Teaching_StartFirst",
                "Teaching_ReplayComplete",
                "Teaching_InvalidElapsed",
                "Button_RestartPractice",
                "Text_RestartPracticeHelp",
                "Label_PracticeRestartError",
                "Status_PracticeRestarted",
            }).OrderBy(key => key, StringComparer.Ordinal).ToArray(), actualKeys);
        }

        [TestMethod]
        public void RepresentativeResources_AreTranslatedForAllSupportedCultures()
        {
            var converter = new LocalizedDisplayConverter();

            LocalizationManager.Current.ChangeCulture("en-US");
            Assert.AreEqual("Add Draft", LocalizationManager.Current.GetString("Button_SubmitOrder"));
            Assert.AreEqual("Status", LocalizationManager.Current.GetString("Column_Status"));
            Assert.AreEqual("Buy", Convert(converter, OrderSide.Buy));
            Assert.AreEqual("Submitted", Convert(converter, OrderStatus.Submitted));

            LocalizationManager.Current.ChangeCulture("zh-TW");
            Assert.AreEqual("新增草稿", LocalizationManager.Current.GetString("Button_SubmitOrder"));
            Assert.AreEqual("狀態", LocalizationManager.Current.GetString("Column_Status"));
            Assert.AreEqual("買進", Convert(converter, OrderSide.Buy));
            Assert.AreEqual("已送出", Convert(converter, OrderStatus.Submitted));

            LocalizationManager.Current.ChangeCulture("ja-JP");
            Assert.AreEqual("下書きを追加", LocalizationManager.Current.GetString("Button_SubmitOrder"));
            Assert.AreEqual("ステータス", LocalizationManager.Current.GetString("Column_Status"));
            Assert.AreEqual("買い", Convert(converter, OrderSide.Buy));
            Assert.AreEqual("送信済み", Convert(converter, OrderStatus.Submitted));
        }

        [TestMethod]
        public void SimulatedMarketResources_AreTranslatedForAllSupportedCultures()
        {
            LocalizationManager.Current.ChangeCulture("en-US");
            Assert.AreEqual("Simulated Market", LocalizationManager.Current.GetString("Heading_SimulatedMarket"));
            Assert.AreEqual("Start Simulation", LocalizationManager.Current.GetString("Button_StartSimulation"));

            LocalizationManager.Current.ChangeCulture("zh-TW");
            Assert.AreEqual("模擬行情", LocalizationManager.Current.GetString("Heading_SimulatedMarket"));
            Assert.AreEqual("開始模擬", LocalizationManager.Current.GetString("Button_StartSimulation"));

            LocalizationManager.Current.ChangeCulture("ja-JP");
            Assert.AreEqual("シミュレーション相場", LocalizationManager.Current.GetString("Heading_SimulatedMarket"));
            Assert.AreEqual("シミュレーション開始", LocalizationManager.Current.GetString("Button_StartSimulation"));
        }

        [TestMethod]
        public void MissingCurrentTranslation_FallsBackToEnglish()
        {
            var resources = new Dictionary<string, IDictionary<string, string>>
            {
                { "en-US", new Dictionary<string, string> { { "Probe", "English fallback" } } },
                { "zh-TW", new Dictionary<string, string>() },
                { "ja-JP", new Dictionary<string, string>() }
            };
            var manager = new LocalizationManager(cultureName => resources[cultureName]);

            manager.ChangeCulture("zh-TW");

            Assert.AreEqual("English fallback", manager.GetString("Probe"));
            Assert.AreEqual("UnknownKey", manager.GetString("UnknownKey"));
        }

        [TestMethod]
        public void ChangeCulture_UpdatesLookupAndRaisesCurrentCultureChanged()
        {
            var manager = new LocalizationManager();
            bool currentCultureChanged = false;
            manager.PropertyChanged += (sender, args) =>
            {
                if (args.PropertyName == nameof(LocalizationManager.CurrentCulture))
                {
                    currentCultureChanged = true;
                }
            };

            manager.ChangeCulture("ja-JP");

            Assert.AreEqual("ja-JP", manager.CurrentCulture.Name);
            Assert.AreEqual("クリア", manager.GetString("Button_Clear"));
            Assert.IsTrue(currentCultureChanged);
        }

        [TestMethod]
        public void ViewModel_ChangingCulture_PreservesStateAndRetranslatesCurrentMessage()
        {
            var viewModel = new MainWindowViewModel
            {
                Symbol = "2330",
                SelectedSide = (OrderSide)999,
                PriceText = "123.5",
                QuantityText = "20"
            };
            var order = new Order
            {
                OrderId = 7,
                Symbol = "0050",
                Side = OrderSide.Buy,
                Price = 100m,
                Quantity = 10,
                Status = OrderStatus.Pending
            };
            viewModel.Orders.Add(order);
            viewModel.SelectedOrder = order;
            viewModel.SubmitCommand.Execute(null);

            Assert.AreEqual("Status: Side is invalid", viewModel.StatusMessage);

            viewModel.SelectedCulture = CultureInfo.GetCultureInfo("zh-TW");

            Assert.AreEqual("狀態：買賣方向不合法", viewModel.StatusMessage);
            Assert.AreEqual("2330", viewModel.Symbol);
            Assert.AreEqual("123.5", viewModel.PriceText);
            Assert.AreEqual("20", viewModel.QuantityText);
            Assert.AreEqual((OrderSide)999, viewModel.SelectedSide);
            Assert.AreEqual(1, viewModel.Orders.Count);
            Assert.AreSame(order, viewModel.Orders[0]);
            Assert.AreSame(order, viewModel.SelectedOrder);
            Assert.AreEqual(OrderStatus.Pending, order.Status);

            viewModel.SelectedCulture = CultureInfo.GetCultureInfo("ja-JP");

            Assert.AreEqual("状態：売買区分が無効です", viewModel.StatusMessage);
        }

        [TestMethod]
        public void ExistingCommands_RemainOperationalAfterCultureChange()
        {
            var viewModel = new MainWindowViewModel();
            viewModel.SelectedCulture = CultureInfo.GetCultureInfo("ja-JP");

            viewModel.SubmitCommand.Execute(null);
            Order submittedOrder = viewModel.Orders[0];
            viewModel.SelectedOrder = submittedOrder;
            viewModel.SendOrderCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Submitted, submittedOrder.Status);

            viewModel.Symbol = "0050";
            viewModel.PriceText = "200";
            viewModel.QuantityText = "2";
            viewModel.SubmitCommand.Execute(null);
            Order cancelledOrder = viewModel.Orders[1];
            viewModel.SelectedOrder = cancelledOrder;
            viewModel.CancelCommand.Execute(null);
            viewModel.ClearCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Cancelled, cancelledOrder.Status);
            Assert.AreEqual(2, viewModel.Orders.Count);
            Assert.AreEqual(string.Empty, viewModel.Symbol);
            Assert.AreEqual("0", viewModel.PriceText);
            Assert.AreEqual("0", viewModel.QuantityText);
        }

        [DataTestMethod]
        [DataRow("en-US", "Offline Replay", "Unfilled Qty (original − filled)", "Active Remaining Qty")]
        [DataRow("zh-TW", "離線重播", "未成交量（原始－成交）", "有效剩餘量")]
        [DataRow("ja-JP", "オフラインリプレイ", "未約定数量（元－約定）", "有効残数量")]
        public void ReplayResources_DistinguishUnfilledFromActiveRemaining(string culture,
            string heading, string unfilled, string active)
        {
            LocalizationManager.Current.ChangeCulture(culture);
            Assert.AreEqual(heading, LocalizationManager.Current.GetString("Heading_OfflineReplay"));
            Assert.AreEqual(unfilled, LocalizationManager.Current.GetString("Column_UnfilledQuantity"));
            Assert.AreEqual(active, LocalizationManager.Current.GetString("Column_ActiveRemainingQuantity"));
            foreach (string key in LocalizationManager.Current.GetResourceKeys(culture))
            {
                string value = LocalizationManager.Current.GetString(key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(value), key);
                Assert.AreNotEqual(key, value, key);
            }
        }

        [TestMethod]
        public void ActualOrderHeaderPresentation_ChangesLanguagesWithoutReplacingOrders()
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    // Load the production declaration, not a copy of its columns.
                    string xaml = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                        "Presentation", "MainWindow.xaml"));
                    var match = Regex.Match(xaml,
                        @"<DataGrid\b[^>]*ItemsSource=""\{Binding Orders\}""[\s\S]*?</DataGrid>");
                    Assert.IsTrue(match.Success);
                    var host = (Grid)XamlReader.Parse(
                        "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:localization=\"clr-namespace:TradingPractice.Wpf.Localization;assembly=TradingPractice.Wpf\" xmlns:c=\"clr-namespace:TradingPractice.Wpf.Converters;assembly=TradingPractice.Wpf\"><Grid.Resources><c:LocalizedDisplayConverter x:Key=\"LocalizedDisplayConverter\"/></Grid.Resources>"
                        + match.Value + "</Grid>");
                    var grid = (DataGrid)host.Children[0];
                    var orders = new[] { new Order { Symbol = "AAPL", Price = 100m, Quantity = 10, Side = OrderSide.Buy } };
                    grid.ItemsSource = orders;
                    string[] cultures = { "en-US", "zh-TW", "ja-JP", "en-US" };
                    string[][] expected =
                    {
                        new[] { "Symbol", "Side", "Price", "Original Qty", "Filled Qty", "Cancelled Qty", "Remaining", "Status" },
                        new[] { "商品代碼", "方向", "價格", "原始數量", "累計成交量", "取消量", "待成交量", "狀態" },
                        new[] { "銘柄コード", "売買区分", "価格", "元の数量", "累計約定数量", "キャンセル数量", "約定待ち数量", "ステータス" },
                        new[] { "Symbol", "Side", "Price", "Original Qty", "Filled Qty", "Cancelled Qty", "Remaining", "Status" }
                    };
                    for (int i = 0; i < cultures.Length; i++)
                    {
                        host.Resources.MergedDictionaries.Clear();
                        host.Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(
                            new Uri("/TradingPractice.Wpf;component/Resources/Strings." + cultures[i] + ".xaml",
                                UriKind.Relative)));
                        host.Measure(new Size(1200, 240));
                        host.Arrange(new Rect(0, 0, 1200, 240));
                        host.UpdateLayout();
                        var headers = VisualChildren(host).OfType<DataGridColumnHeader>()
                            .Where(h => h.Column != null).OrderBy(h => h.Column.DisplayIndex).ToArray();
                        Assert.AreEqual(8, headers.Length);
                        for (int column = 0; column < 8; column++)
                            Assert.AreEqual(expected[i][column], string.Concat(VisualChildren(headers[column])
                                .OfType<TextBlock>().Select(t => t.Text)), cultures[i] + " column " + column);
                        Assert.AreSame(orders, grid.ItemsSource);
                        Assert.AreEqual(100m, orders[0].Price);
                    }
                }
                catch (Exception ex) { failure = ex; }
                finally { System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start(); thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static IEnumerable<DependencyObject> VisualChildren(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                yield return child;
                foreach (var descendant in VisualChildren(child)) yield return descendant;
            }
        }

        private static string Convert(LocalizedDisplayConverter converter, object value)
        {
            return (string)converter.Convert(
                new[] { value, LocalizationManager.Current.CurrentCulture },
                typeof(string),
                null,
                CultureInfo.InvariantCulture);
        }
    }
}
