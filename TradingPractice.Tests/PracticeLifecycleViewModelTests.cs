using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.Integration;
using TradingPractice.Wpf.ViewModels;

namespace TradingPractice.Tests
{
    [TestClass]
    public class PracticeLifecycleViewModelTests
    {
        private static readonly DateTimeOffset Time = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);

        [TestMethod]
        public void SimplifiedWorkspace_HasEightOrderColumnsAndSeparateMaintenance()
        {
            string xaml = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Presentation", "MainWindow.xaml"));
            Assert.IsFalse(xaml.Contains("{Binding StartSimulationCommand}"));
            Assert.IsFalse(xaml.Contains("{Binding RestartTeachingScenarioCommand}"));
            var maintenance = System.Text.RegularExpressions.Regex.Match(xaml, "<TabItem x:Name=\"MaintenanceTab\"[\\s\\S]*?</TabItem>");
            Assert.IsTrue(maintenance.Success);
            StringAssert.Contains(maintenance.Value, "x:Name=\"LoadReplayButton\"");
            StringAssert.Contains(xaml, "x:Name=\"OrderDetails\"");
            var language = System.Text.RegularExpressions.Regex.Match(xaml, "<Expander x:Name=\"LanguageSettings\"[\\s\\S]*?</Expander>");
            StringAssert.Contains(language.Value, "x:Name=\"LanguageComboBox\"");
            var grid = System.Text.RegularExpressions.Regex.Match(xaml, "<DataGrid x:Name=\"OrdersDataGrid\"[\\s\\S]*?</DataGrid>");
            Assert.AreEqual(8, System.Text.RegularExpressions.Regex.Matches(grid.Value, "<DataGridTextColumn Width=").Count);
            Assert.IsFalse(grid.Value.Contains("{Binding UnfilledQuantity}"));
            Assert.IsFalse(grid.Value.Contains("{Binding CoreOrderId}"));
        }

        [TestMethod]
        public void PracticeViewModel_NoLongerExposesRandomMarketControls()
        {
            Assert.IsNull(typeof(MainWindowViewModel).GetProperty("StartSimulationCommand"));
            Assert.IsNull(typeof(MainWindowViewModel).GetProperty("MarketQuotes"));
        }

        [TestMethod]
        public void ActivePractice_HintsUseAutomaticFlowAndMainReasonsExcludeDiagnostics()
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new FakeEnvironment(), dispatcher))
            {
                vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US"); dispatcher.Drain();
                Begin(vm, dispatcher);
                Assert.IsFalse(vm.TeachingNextText.Contains("Load"));
                Assert.IsFalse(vm.PrimaryActionReasons.Contains("Load Replay"));
                Assert.IsFalse(vm.PrimaryActionReasons.Contains("Advance"));
                StringAssert.Contains(vm.PrimaryActionReasons, "Send");
                Assert.IsTrue(vm.DisabledActionReasons.Contains("Load Replay"));
                vm.Dispose();
                StringAssert.Contains(vm.PrimaryActionReasons, "Practice again");
            }
        }

        [DataTestMethod]
        [DataRow("en-US", "Load Replay: Practice is active. Use Restart entire practice to reload.", "Enter a CSV path.")]
        [DataRow("zh-TW", "載入重播：練習進行中，請使用完整練習重開重新載入。", "請輸入CSV路徑。")]
        [DataRow("ja-JP", "リプレイを読み込む：練習中です。再読込みには練習全体をやり直してください。", "CSVパスを入力してください。")]
        public void ActivePractice_LoadReasonExplainsRestart_NotMissingPath(string language, string expected, string missing)
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new FakeEnvironment(), dispatcher))
            {
                var culture = vm.SelectedCulture;
                try
                {
                    vm.SelectedCulture = CultureInfo.GetCultureInfo(language); dispatcher.Drain();
                    Assert.IsTrue(vm.LoadReplayCommand.CanExecute(null));
                    Begin(vm, dispatcher);
                    Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
                    StringAssert.Contains(vm.DisabledActionReasons, expected);
                    Assert.IsFalse(vm.DisabledActionReasons.Contains(missing));
                    Draft(vm, dispatcher);
                    StringAssert.Contains(vm.DisabledActionReasons, expected);
                    var order = vm.Orders[0]; var progress = vm.TeachingProgress;
                    vm.LoadReplayCommand.Execute(null); dispatcher.Drain();
                    Assert.AreSame(order, vm.Orders[0]); Assert.AreSame(progress, vm.TeachingProgress);
                    vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(0, vm.Orders.Count);
                    Assert.IsTrue(vm.IsReplayLoaded);
                    Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
                    StringAssert.Contains(vm.DisabledActionReasons, expected);
                    Assert.IsFalse(vm.DisabledActionReasons.Contains(missing));
                }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
            }
        }

        [TestMethod]
        public void ActualPracticePanel_BindsEntryAndKeepsTaskVisibleWithoutSteps()
        {
            Exception failure = null;
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    string xaml = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Presentation", "MainWindow.xaml"));
                    var match = System.Text.RegularExpressions.Regex.Match(xaml, "<Border Grid.Column=\"2\"[\\s\\S]*?</Border>");
                    Assert.IsTrue(match.Success);
                    var host = (System.Windows.Controls.Grid)System.Windows.Markup.XamlReader.Parse(
                        "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:localization=\"clr-namespace:TradingPractice.Wpf.Localization;assembly=TradingPractice.Wpf\" xmlns:c=\"clr-namespace:TradingPractice.Wpf.Converters;assembly=TradingPractice.Wpf\"><Grid.Resources><c:LocalizedDisplayConverter x:Key=\"LocalizedDisplayConverter\"/></Grid.Resources>" + match.Value + "</Grid>");
                    var dispatcher = new QueueDispatcher();
                    using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
                    {
                        host.DataContext = vm;
                        host.Measure(new System.Windows.Size(360, 900));
                        host.Arrange(new System.Windows.Rect(0, 0, 360, 900)); host.UpdateLayout();
                        var begin = (System.Windows.Controls.Button)host.FindName("BeginPracticeButton");
                        var scenario = (System.Windows.Controls.ComboBox)host.FindName("TeachingScenarioComboBox");
                        var task = (System.Windows.Controls.TextBlock)host.FindName("PracticeTaskTextBlock");
                        var steps = (System.Windows.Controls.StackPanel)host.FindName("TeachingStepsPanel");
                        Assert.AreSame(vm.BeginPracticeCommand, begin.Command);
                        Assert.IsTrue(scenario.IsEnabled);
                        Assert.AreEqual(System.Windows.Visibility.Collapsed, steps.Visibility);
                        StringAssert.Contains(task.Text, "AAPL"); Assert.AreEqual(System.Windows.Visibility.Visible, task.Visibility);
                        begin.Command.Execute(null); dispatcher.Drain(); host.UpdateLayout();
                        Assert.IsFalse(scenario.IsEnabled); Assert.IsFalse(begin.Command.CanExecute(null));
                        foreach (string language in new[] { "en-US", "zh-TW", "ja-JP" })
                        {
                            host.Resources.MergedDictionaries.Clear();
                            host.Resources.MergedDictionaries.Add((System.Windows.ResourceDictionary)System.Windows.Application.LoadComponent(
                                new Uri("/TradingPractice.Wpf;component/Resources/Strings." + language + ".xaml", UriKind.Relative)));
                            vm.SelectedCulture = CultureInfo.GetCultureInfo(language); dispatcher.Drain(); host.UpdateLayout();
                            Assert.AreEqual(vm.PracticeTaskText, task.Text);
                            Assert.IsFalse(string.IsNullOrWhiteSpace((string)begin.Content));
                        }
                        vm.TeachingEnabled = true; dispatcher.Drain(); host.UpdateLayout();
                        Assert.AreEqual(System.Windows.Visibility.Visible, steps.Visibility);
                        vm.TeachingEnabled = false; dispatcher.Drain(); host.UpdateLayout();
                        Assert.AreEqual(System.Windows.Visibility.Collapsed, steps.Visibility);
                        Assert.IsTrue(vm.PracticeHasUsedHints);
                        Draft(vm, dispatcher); vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                        vm.CancelCommand.Execute(null); dispatcher.Drain(); host.UpdateLayout();
                        Assert.IsTrue(vm.TeachingProgress.IsCompleted);
                        Assert.IsTrue(scenario.IsEnabled); Assert.IsTrue(begin.IsEnabled);
                        scenario.SelectedItem = TutorialScenarioDefinition.ValidDraft;
                        dispatcher.Drain(); host.UpdateLayout();
                        Assert.AreSame(TutorialScenarioDefinition.ValidDraft, vm.SelectedScenario);
                        begin.Command.Execute(null); dispatcher.Drain(); host.UpdateLayout();
                        Assert.IsFalse(scenario.IsEnabled); Assert.IsFalse(begin.IsEnabled);
                        Assert.AreEqual(0, vm.Orders.Count);
                        vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US"); dispatcher.Drain();
                    }
                }
                catch (Exception ex) { failure = ex; }
                finally { System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            thread.SetApartmentState(System.Threading.ApartmentState.STA); thread.Start(); thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        [DataTestMethod]
        [DataRow("en-US", "Independent practice", "Guided practice", "Guided completion")]
        [DataRow("zh-TW", "獨立練習", "引導練習", "引導完成")]
        [DataRow("ja-JP", "自主練習", "ガイド付き練習", "ガイド付き完了")]
        public void PracticePresentation_TracksQualificationWithoutChangingTradingState(string language, string independent, string guided, string completed)
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                var culture = vm.SelectedCulture;
                try
                {
                    vm.SelectedCulture = CultureInfo.GetCultureInfo(language); dispatcher.Drain();
                    StringAssert.Contains(vm.PracticeTaskText, "AAPL"); StringAssert.Contains(vm.PracticeTaskText, "100");
                    Begin(vm, dispatcher);
                    Assert.AreEqual(independent, vm.PracticeStatusText);
                    var order = Draft(vm, dispatcher); var progress = vm.TeachingProgress;
                    bool notified = false;
                    vm.PropertyChanged += (s,e) => { if(e.PropertyName == nameof(vm.PracticeStatusText))
                        { Assert.IsTrue(dispatcher.IsDispatching); notified = true; } };
                    vm.TeachingEnabled = true; dispatcher.Drain();
                    Assert.AreEqual(guided, vm.PracticeStatusText);
                    vm.TeachingEnabled = false; dispatcher.Drain();
                    Assert.AreEqual(guided, vm.PracticeStatusText); Assert.IsTrue(notified);
                    Assert.AreSame(order, vm.SelectedOrder); Assert.AreSame(progress, vm.TeachingProgress);
                    vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    vm.CancelCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(completed, vm.PracticeStatusText);
                    Assert.AreEqual(4L, order.FilledQuantity); Assert.AreEqual(6L, order.CancelledQuantity);
                    vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(independent, vm.PracticeStatusText);
                }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
            }
        }

        [TestMethod]
        public void AutoStart_WaitsForAllPendingReports_AndNonTargetAcceptanceCanStart()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher); var first = Draft(vm, dispatcher);
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                vm.Symbol = "MSFT"; vm.PriceText = "99"; vm.QuantityText = "5";
                vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[1]; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                var sink = env.Capture();
                sink(new OrderReport("TP-2", "CORE-2", OrderReportKind.Accepted, OrderStatus.Submitted,
                    5, 0, 0, 0, null, Time, 1)); dispatcher.Drain();
                Assert.AreEqual(0, env.Starts);
                sink(new OrderReport(first.ClientOrderId, null, OrderReportKind.Rejected, OrderStatus.Rejected,
                    10, 0, 0, 0, null, Time, 2, "Rejected", "test")); dispatcher.Drain();
                Assert.AreEqual(1, env.Starts); Assert.AreEqual(1, env.Advances.Count);
                Assert.AreEqual(TimeSpan.Zero, env.Advances[0]);
                Assert.AreEqual(2, env.Submits.Count);
                Assert.AreEqual(PracticeCompletionKind.NotCompleted, vm.PracticeCompletion);
            }
        }

        [TestMethod]
        public void PracticeAutoReplay_WaitsForAcceptedAndCancelledReports_UsesFixedElapsedOnce()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher); Draft(vm, dispatcher);
                vm.ReplayAdvanceMilliseconds = 9999; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(0, env.Starts); Assert.AreEqual(0, env.Advances.Count);
                var sink = env.Capture(); sink(Accepted()); sink(Accepted());
                Assert.AreEqual(0, env.Starts); dispatcher.Drain();
                Assert.AreEqual(1, env.Starts); CollectionAssert.AreEqual(new[] { TimeSpan.Zero }, env.Advances);
                sink(new OrderReport("TP-1", "CORE-1", OrderReportKind.Fill, OrderStatus.PartiallyFilled,
                    10, 4, 4, 0, 100m, Time, 2)); dispatcher.Drain();
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(1, env.Advances.Count);
                var cancel = new OrderReport("TP-1", "CORE-1", OrderReportKind.Cancelled,
                    OrderStatus.Cancelled, 10, 0, 4, 6, null, Time, 3);
                sink(cancel); sink(cancel); dispatcher.Drain();
                CollectionAssert.AreEqual(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(1) }, env.Advances);
                Assert.AreEqual(9999d, vm.ReplayAdvanceMilliseconds); // automatic elapsed does not rewrite manual input
            }
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void AutoReplayFailure_DoesNotRetryOnDuplicateReport(bool startFails)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment { FailStart = startFails, FailAdvance = !startFails };
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher); Draft(vm, dispatcher); vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                var sink = env.Capture(); sink(Accepted()); dispatcher.Drain();
                Assert.AreEqual(1, env.Starts); Assert.AreEqual(startFails ? 0 : 1, env.Advances.Count);
                Assert.AreEqual(startFails ? "start failed" : "advance failed", vm.ReplayErrorMessage);
                sink(Accepted()); dispatcher.Drain();
                Assert.AreEqual(1, env.Starts); Assert.AreEqual(startFails ? 0 : 1, env.Advances.Count);
            }
        }

        [TestMethod]
        public void QueuedAutoReplay_IsDroppedAfterRestartOrDispose()
        {
            foreach (bool dispose in new[] { false, true })
            {
                var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
                using (var vm = Create(env, dispatcher))
                {
                    Begin(vm, dispatcher); Draft(vm, dispatcher); vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    env.Capture()(Accepted());
                    if (dispose) vm.Dispose(); else vm.RestartPracticeCommand.Execute(null);
                    dispatcher.Drain(); Assert.AreEqual(0, env.Starts); Assert.AreEqual(0, env.Advances.Count);
                }
            }
        }

        [TestMethod]
        public void RealCsv_OtherValidOrderConsumesLiquidity_TaskDoesNotFalselyComplete()
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                Begin(vm, dispatcher);
                vm.Symbol = "AAPL"; vm.SelectedSide = OrderSide.Buy; vm.PriceText = "100"; vm.QuantityText = "2";
                vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[0]; dispatcher.Drain();
                var other = vm.SelectedOrder;
                var target = Draft(vm, dispatcher);
                vm.SelectedOrder = other; dispatcher.Drain();
                vm.SendOrderCommand.Execute(null);
                vm.SelectedOrder = target;
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.PartiallyFilled, target.Status);
                Assert.AreEqual(2L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                vm.StartReplayCommand.Execute(null); dispatcher.Drain();
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(2L, other.FilledQuantity);
                Assert.AreEqual(2L, target.FilledQuantity); // shared tick volume is four, not four per order
                StringAssert.Contains(vm.PracticeOutcomeText, "filled 2");
                Assert.IsFalse(vm.PracticeOutcomeText.Contains("Restart the practice"));
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(8L, target.CancelledQuantity); Assert.AreEqual(0L, target.ActiveRemainingQuantity);
                StringAssert.Contains(vm.PracticeOutcomeText, "cancelled 8");
                StringAssert.Contains(vm.PracticeOutcomeText, "active remaining 0");
                StringAssert.Contains(vm.PracticeOutcomeText, "Restart the practice");
                string outcome = vm.PracticeOutcomeText;
                vm.SelectedOrder = other; dispatcher.Drain();
                Assert.AreEqual(outcome, vm.PracticeOutcomeText);
                vm.ReplayAdvanceMilliseconds = 1000; dispatcher.Drain();
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(2L, target.FilledQuantity);
                Assert.AreEqual(PracticeCompletionKind.NotCompleted, vm.PracticeCompletion);
                Assert.IsTrue(vm.RestartPracticeCommand.CanExecute(null));
                vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual("", vm.PracticeOutcomeText);
            }
        }

        [DataTestMethod]
        [DataRow("en-US", "filled 10", "Restart the practice")]
        [DataRow("zh-TW", "成交 10", "重新開始練習")]
        [DataRow("ja-JP", "約定 10", "練習を最初から")]
        public void PracticeOutcome_UsesAppliedProjectionAndLocalizedFeedbackWithoutHints(string language, string filled, string restart)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                var culture = vm.SelectedCulture;
                try
                {
                    vm.SelectedCulture = CultureInfo.GetCultureInfo(language); dispatcher.Drain();
                    Assert.AreEqual("", vm.PracticeOutcomeText);
                    Begin(vm, dispatcher); var order = Draft(vm, dispatcher);
                    vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    var sink = env.Capture(); sink(Accepted()); dispatcher.Drain();
                    Assert.AreEqual("", vm.PracticeOutcomeText);
                    bool notified = false;
                    vm.PropertyChanged += (s, e) => { if(e.PropertyName == nameof(vm.PracticeOutcomeText))
                        { Assert.IsTrue(dispatcher.IsDispatching); notified = true; } };
                    sink(new OrderReport("TP-1", "CORE-1", OrderReportKind.Fill, OrderStatus.Filled,
                        10, 10, 10, 0, 100m, Time, 2));
                    Assert.AreEqual("", vm.PracticeOutcomeText); dispatcher.Drain();
                    StringAssert.Contains(vm.PracticeOutcomeText, filled);
                    StringAssert.Contains(vm.PracticeOutcomeText, restart);
                    Assert.IsTrue(notified); Assert.IsFalse(vm.TeachingEnabled);
                    Assert.AreEqual(PracticeCompletionKind.NotCompleted, vm.PracticeCompletion);
                    string evidence = vm.PracticeOutcomeText;
                    sink(Accepted()); dispatcher.Drain();
                    Assert.AreEqual(evidence, vm.PracticeOutcomeText);
                    Assert.AreEqual(10L, order.FilledQuantity);
                }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
            }
        }

        [TestMethod]
        public void QueuedSendStillRechecksGeneralPendingState()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher); var order = Draft(vm, dispatcher);
                vm.SendOrderCommand.Execute(null); Assert.IsTrue(order.TryCancel()); dispatcher.Drain();
                Assert.AreEqual(0, env.Submits.Count); Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
            }
        }

        [TestMethod]
        public void QueuedPathAndRestartObserver_CannotOverwriteCommittedFixturePath()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                vm.Orders.CollectionChanged += (s, e) =>
                {
                    if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
                        vm.ReplayCsvPath = "reentrant.csv";
                };
                vm.BeginPracticeCommand.Execute(null);
                vm.ReplayCsvPath = "old-queued.csv"; dispatcher.Drain();
                Assert.AreEqual(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv"), vm.ReplayCsvPath);
                Assert.AreEqual(vm.ReplayCsvPath, env.LastLoadPath); Assert.AreEqual(1, env.Loads);
            }
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow("not-the-practice-fixture.csv")]
        public void FixedPracticeBeginAndRestart_LoadBundledFixtureRegardlessOfInputPath(string enteredPath)
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                vm.ReplayCsvPath = enteredPath; dispatcher.Drain();
                Assert.IsTrue(vm.BeginPracticeCommand.CanExecute(null));
                Begin(vm, dispatcher);
                string expectedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv");
                Assert.AreEqual(expectedPath, vm.ReplayCsvPath);
                Assert.IsTrue(vm.IsReplayLoaded); Assert.IsFalse(vm.IsReplayStarted);
                var first = Draft(vm, dispatcher);
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                vm.StartReplayCommand.Execute(null); dispatcher.Drain();
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(4L, first.FilledQuantity); Assert.AreEqual(100m, first.LastFillPrice);
                var generation = vm.TeachingProgress.Generation;
                vm.ReplayCsvPath = enteredPath; dispatcher.Drain();
                Assert.IsTrue(vm.RestartPracticeCommand.CanExecute(null));
                vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(expectedPath, vm.ReplayCsvPath);
                Assert.AreNotEqual(generation, vm.TeachingProgress.Generation);
                Assert.AreEqual(0, vm.Orders.Count); Assert.IsTrue(vm.IsReplayLoaded); Assert.IsFalse(vm.IsReplayStarted);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void FixedFixtureLoadFailure_PreservesPathTradingAndAttempt(bool alreadyActive)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                if (alreadyActive) Begin(vm, dispatcher);
                var order = Draft(vm, dispatcher); var progress = vm.TeachingProgress;
                vm.ReplayCsvPath = "keep-my-input.csv"; dispatcher.Drain(); env.FailLoad = true;
                if (alreadyActive) vm.RestartPracticeCommand.Execute(null); else vm.BeginPracticeCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv"), env.LastLoadPath);
                Assert.AreEqual("keep-my-input.csv", vm.ReplayCsvPath);
                Assert.AreSame(order, vm.SelectedOrder); Assert.AreSame(progress, vm.TeachingProgress);
                Assert.AreEqual(alreadyActive, vm.IsPracticeActive); Assert.AreEqual("load failed", vm.PracticeRestartErrorMessage);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void GeneralRestartAndOtherPractice_StillUseExplicitPath(bool otherPractice)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                if (otherPractice) vm.SelectedScenario = TutorialScenarioDefinition.SubmitOrder;
                vm.ReplayCsvPath = ""; dispatcher.Drain();
                Assert.IsFalse(vm.RestartPracticeCommand.CanExecute(null));
                if (otherPractice) Assert.IsFalse(vm.BeginPracticeCommand.CanExecute(null));
                vm.ReplayCsvPath = "custom.csv"; dispatcher.Drain();
                if (otherPractice) Begin(vm, dispatcher); else { vm.RestartPracticeCommand.Execute(null); dispatcher.Drain(); }
                Assert.AreEqual("custom.csv", env.LastLoadPath); Assert.AreEqual("custom.csv", vm.ReplayCsvPath);
                Assert.AreEqual(otherPractice, vm.IsPracticeActive);
            }
        }

        [TestMethod]
        public void TaskComparison_IsOrdinalRejectsNullAndDoesNotMutateDraft()
        {
            var task = TutorialScenarioDefinition.PartialFillCancel;
            Assert.ThrowsException<ArgumentNullException>(() => task.GetDraftMismatch(null));
            var order = new Order { Symbol = "aapl", Side = OrderSide.Buy, Price = 100m, Quantity = 10 };
            Assert.AreEqual(TutorialDraftMismatch.Symbol, task.GetDraftMismatch(order));
            Assert.AreEqual("aapl", order.Symbol); Assert.AreEqual(OrderStatus.Pending, order.Status);
            order.Symbol = "AAPL";
            Assert.AreEqual(TutorialDraftMismatch.None, task.GetDraftMismatch(order));
            order.Symbol = "MSFT"; order.Side = OrderSide.Sell; order.Price = 99m; order.Quantity = 5;
            Assert.AreEqual(TutorialDraftMismatch.Symbol | TutorialDraftMismatch.Side |
                TutorialDraftMismatch.Price | TutorialDraftMismatch.Quantity, task.GetDraftMismatch(order));
            Assert.AreEqual(TutorialDraftMismatch.None, TutorialScenarioDefinition.SubmitOrder.GetDraftMismatch(order));
            Assert.AreEqual("MSFT", order.Symbol); Assert.AreEqual(OrderSide.Sell, order.Side);
            Assert.AreEqual(99m, order.Price); Assert.AreEqual(5L, order.Quantity);
        }

        [DataTestMethod]
        [DataRow("MSFT", OrderSide.Buy, "100", "10", "Symbol: expected AAPL, actual MSFT.")]
        [DataRow("AAPL", OrderSide.Sell, "100", "10", "Side: expected Buy, actual Sell.")]
        [DataRow("AAPL", OrderSide.Buy, "99", "10", "Price: expected 100, actual 99.")]
        [DataRow("AAPL", OrderSide.Buy, "100", "5", "Quantity: expected 10, actual 5.")]
        public void PracticeMismatch_AllowsOrdinarySendWithoutCompletingTask(
            string symbol, OrderSide side, string price, string quantity, string reason)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                var culture = vm.SelectedCulture;
                try
                {
                    vm.SelectedCulture = CultureInfo.GetCultureInfo("en-US"); Begin(vm, dispatcher);
                    vm.Symbol = symbol; vm.SelectedSide = side; vm.PriceText = price; vm.QuantityText = quantity;
                    vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[0]; dispatcher.Drain();
                    var wrong = vm.SelectedOrder;
                    Assert.AreEqual(1, vm.Orders.Count); Assert.AreEqual(OrderStatus.Pending, wrong.Status);
                    Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                    Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                    Assert.IsFalse(vm.DisabledActionReasons.Contains(reason));
                    vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(1, env.Submits.Count); Assert.AreEqual(OrderStatus.Pending, wrong.Status);
                    Assert.AreEqual(1L, env.Submits[0].CommandSequence);
                    Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                    Assert.AreEqual(PracticeCompletionKind.NotCompleted, vm.PracticeCompletion);
                    Assert.IsFalse(vm.PracticeHasUsedHints);
                    Assert.IsFalse(vm.SendOrderCommand.CanExecute(null)); // still awaiting acceptance
                    vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(1, env.Submits.Count);
                    var correct = Draft(vm, dispatcher);
                    Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                    vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                    Assert.AreEqual(2, env.Submits.Count); Assert.AreEqual(2L, env.Submits[1].CommandSequence);
                    Assert.AreEqual(correct.ClientOrderId, env.Submits[1].ClientOrderId);
                }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
            }
        }

        [DataTestMethod]
        [DataRow("en-US", "Symbol: expected AAPL, actual MSFT.", "Side: expected Buy, actual Sell.", "Price: expected 100, actual 99.", "Quantity: expected 10, actual 5.")]
        [DataRow("zh-TW", "商品代碼：預期 AAPL，目前 MSFT。", "方向：預期 買進，目前 賣出。", "價格：預期 100，目前 99。", "數量（股）：預期 10，目前 5。")]
        [DataRow("ja-JP", "銘柄コード：指定 AAPL、現在 MSFT。", "売買区分：指定 買い、現在 売り。", "価格：指定 100、現在 99。", "数量（株）：指定 10、現在 5。")]
        public void LanguageSwitch_DoesNotTurnTaskDifferencesIntoSendRestrictions(string language,
            string symbol, string side, string price, string quantity)
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new FakeEnvironment(), dispatcher))
            {
                var culture = vm.SelectedCulture;
                try
                {
                    Begin(vm, dispatcher);
                    vm.Symbol = "MSFT"; vm.SelectedSide = OrderSide.Sell; vm.PriceText = "99"; vm.QuantityText = "5";
                    vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[0]; dispatcher.Drain();
                    var order = vm.SelectedOrder; var progress = vm.TeachingProgress;
                    bool notified = false;
                    vm.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(vm.DisabledActionReasons))
                        { Assert.IsTrue(dispatcher.IsDispatching); notified = true; } };
                    vm.SelectedCulture = CultureInfo.GetCultureInfo(language); dispatcher.Drain();
                    Assert.IsFalse(vm.DisabledActionReasons.Contains(symbol)); Assert.IsFalse(vm.DisabledActionReasons.Contains(side));
                    Assert.IsFalse(vm.DisabledActionReasons.Contains(price)); Assert.IsFalse(vm.DisabledActionReasons.Contains(quantity));
                    Assert.IsTrue(vm.SendOrderCommand.CanExecute(null)); Assert.AreSame(order, vm.SelectedOrder);
                    Assert.AreSame(progress, vm.TeachingProgress); Assert.IsTrue(vm.IsIndependentPracticeEligible);
                    // Selecting a correct draft refreshes the existing bound explanation.
                    Draft(vm, dispatcher); Assert.IsTrue(notified); Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                    Assert.IsFalse(vm.DisabledActionReasons.Contains(symbol));
                }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void GeneralModeAndTeachingOnly_KeepOrdinarySubmissionRules(bool hints)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                vm.TeachingEnabled = hints; vm.LoadReplayCommand.Execute(null); dispatcher.Drain();
                vm.Symbol = "MSFT"; vm.SelectedSide = OrderSide.Sell; vm.PriceText = "99"; vm.QuantityText = "5";
                vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[0]; dispatcher.Drain();
                Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null); dispatcher.Drain(); Assert.AreEqual(1, env.Submits.Count);
                Assert.AreEqual("MSFT", env.Submits[0].Symbol); Assert.IsFalse(vm.IsPracticeActive);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ScenariosWithoutFixedTargets_DoNotAcquireArtificialRestrictions(bool draftOnly)
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                vm.SelectedScenario = draftOnly ? TutorialScenarioDefinition.ValidDraft : TutorialScenarioDefinition.SubmitOrder;
                dispatcher.Drain(); Begin(vm, dispatcher);
                vm.Symbol = "MSFT"; vm.SelectedSide = OrderSide.Sell; vm.PriceText = "99"; vm.QuantityText = "5";
                vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[0]; dispatcher.Drain();
                Assert.IsTrue(vm.SendOrderCommand.CanExecute(null)); vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(1, env.Submits.Count);
            }
        }

        [TestMethod]
        public void QueuedSendUsesCurrentValidQuantity_NotTaskQuantity()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher); var order = Draft(vm, dispatcher);
                vm.SendOrderCommand.Execute(null); order.Quantity = 5; dispatcher.Drain();
                Assert.AreEqual(1, env.Submits.Count); Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.AreEqual(5L, env.Submits[0].OriginalQuantity);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                order.Quantity = 10; vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(1, env.Submits.Count); Assert.AreEqual(1L, env.Submits[0].CommandSequence);
            }
        }

        [DataTestMethod]
        [DataRow(false, false, PracticeCompletionKind.Independent)]
        [DataRow(true, false, PracticeCompletionKind.Guided)]
        [DataRow(false, true, PracticeCompletionKind.Guided)]
        public void RealCsv_AttemptCompletesOnlyAfterLaterTick_AndHintsCannotRestoreEligibility(
            bool initialHints, bool useHints, PracticeCompletionKind expected)
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                vm.TeachingEnabled = initialHints; dispatcher.Drain();
                vm.BeginPracticeCommand.Execute(null);
                Assert.IsFalse(vm.IsPracticeActive); dispatcher.Drain();
                Assert.IsTrue(vm.IsPracticeActive); Assert.IsTrue(vm.IsReplayLoaded);
                Assert.AreEqual(!initialHints, vm.IsIndependentPracticeEligible);
                var order = Draft(vm, dispatcher);
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(3, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(1L, vm.TeachingProgress.LastCommandResult.CommandSequence);
                vm.StartReplayCommand.Execute(null); dispatcher.Drain();
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(4L, order.FilledQuantity);
                var progress = vm.TeachingProgress;
                if (useHints) { vm.TeachingEnabled = true; dispatcher.Drain(); }
                vm.TeachingEnabled = false; dispatcher.Drain();
                Assert.AreSame(progress, vm.TeachingProgress);
                Assert.AreEqual(initialHints || useHints, vm.PracticeHasUsedHints);
                Assert.AreEqual(!(initialHints || useHints), vm.IsIndependentPracticeEligible);
                Assert.IsTrue(vm.IsPracticeActive);
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(expected, vm.PracticeCompletion);
                Assert.AreEqual("", vm.PracticeOutcomeText); // later tick was automatically processed
                vm.ReplayAdvanceMilliseconds = 1000; dispatcher.Drain();
                vm.AdvanceReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(expected, vm.PracticeCompletion);
                Assert.AreEqual("", vm.PracticeOutcomeText);
                Assert.AreEqual(10, order.Quantity); Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.CancelledQuantity); Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity); Assert.AreEqual(3L, order.LastAppliedEventSequence);
                Assert.AreEqual(Time.AddSeconds(1), vm.ReplayVirtualTimeUtc);
                Assert.IsTrue(vm.IsReplayCompleted);
                vm.TeachingEnabled = true; dispatcher.Drain(); // completed result is historical, not regraded
                Assert.AreEqual(expected, vm.PracticeCompletion);
                Assert.AreEqual(initialHints || useHints, vm.PracticeHasUsedHints);
            }
        }

        [TestMethod]
        public void OnlyFullSuccessfulRestartResetsEligibility_ScenarioAndTeachingResetCannotBypass()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher);
                Assert.AreEqual(0, vm.Orders.Count);
                Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
                vm.LoadReplayCommand.Execute(null); dispatcher.Drain();
                Assert.AreEqual(1, env.Loads); // active gate, independent of the existing Orders gate
                var order = Draft(vm, dispatcher);
                vm.TeachingEnabled = true; vm.TeachingEnabled = false; dispatcher.Drain();
                var progress = vm.TeachingProgress;
                Assert.IsFalse(vm.IsIndependentPracticeEligible);
                Assert.IsFalse(vm.BeginPracticeCommand.CanExecute(null));
                Assert.IsFalse(vm.RestartTeachingScenarioCommand.CanExecute(null));
                Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
                vm.BeginPracticeCommand.Execute(null); vm.RestartTeachingScenarioCommand.Execute(null);
                vm.SelectedScenario = TutorialScenarioDefinition.ValidDraft; vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreSame(progress, vm.TeachingProgress); Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreSame(TutorialScenarioDefinition.PartialFillCancel, vm.SelectedScenario);
                Assert.AreEqual(1, env.Loads);
                var culture = vm.SelectedCulture;
                try { vm.SelectedCulture = CultureInfo.GetCultureInfo("ja-JP"); dispatcher.Drain();
                    Assert.IsFalse(vm.IsIndependentPracticeEligible); Assert.AreSame(progress, vm.TeachingProgress); }
                finally { vm.SelectedCulture = culture; dispatcher.Drain(); }
                env.FailLoad = true; vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreSame(progress, vm.TeachingProgress); Assert.AreSame(order, vm.SelectedOrder);
                Assert.IsFalse(vm.IsIndependentPracticeEligible);
                Assert.AreEqual("load failed", vm.PracticeRestartErrorMessage);
                env.FailLoad = false; vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreNotEqual(progress.Generation, vm.TeachingProgress.Generation);
                Assert.IsTrue(vm.IsIndependentPracticeEligible); Assert.IsFalse(vm.PracticeHasUsedHints);
                Assert.AreEqual(0, vm.Orders.Count); Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(PracticeCompletionKind.NotCompleted, vm.PracticeCompletion);
            }
        }

        [TestMethod]
        public void FailedBeginPreservesLegacyState_AndOrdinaryTeachingIsNotPractice()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                var order = Draft(vm, dispatcher); var progress = vm.TeachingProgress;
                vm.TeachingEnabled = true; dispatcher.Drain();
                Assert.IsFalse(vm.IsPracticeActive); Assert.IsFalse(vm.IsIndependentPracticeEligible);
                env.FailLoad = true; vm.BeginPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.IsFalse(vm.IsPracticeActive); Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreSame(progress, vm.TeachingProgress); Assert.IsTrue(vm.TeachingEnabled);
                env.FailLoad = false; Begin(vm, dispatcher);
                Assert.IsTrue(vm.PracticeHasUsedHints); Assert.IsFalse(vm.IsIndependentPracticeEligible);
                Assert.AreEqual(0, vm.Orders.Count);
            }
            using (var local = new MainWindowViewModel())
                Assert.IsFalse(local.BeginPracticeCommand.CanExecute(null));
        }

        [TestMethod]
        public void OldQueuedHintsReportsAndResetNotificationReentryCannotPolluteNewAttempt()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                Begin(vm, dispatcher); Draft(vm, dispatcher); var sink = env.Capture();
                var old = vm.TeachingProgress.Generation;
                bool sawReset = false;
                vm.Orders.CollectionChanged += (s, e) =>
                {
                    if (e.Action != System.Collections.Specialized.NotifyCollectionChangedAction.Reset) return;
                    sawReset = true; Assert.IsTrue(dispatcher.IsDispatching);
                    Assert.IsTrue(vm.IsIndependentPracticeEligible);
                    vm.TeachingEnabled = true; // reject synchronous reset observer reentry
                    vm.BeginPracticeCommand.Execute(null);
                };
                vm.RestartPracticeCommand.Execute(null);
                vm.TeachingEnabled = true; // queued in old generation, delivered after restart
                sink(Accepted()); dispatcher.Drain();
                Assert.IsTrue(sawReset); Assert.AreNotEqual(old, vm.TeachingProgress.Generation);
                Assert.IsFalse(vm.TeachingEnabled); Assert.IsFalse(vm.PracticeHasUsedHints);
                Assert.IsTrue(vm.IsIndependentPracticeEligible); Assert.AreEqual(2, env.Loads);
                var order = Draft(vm, dispatcher); sink(Accepted()); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.IsNull(vm.TeachingProgress.LastReport); Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount);
                Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
            }
        }

        [TestMethod]
        public void NotificationsUseDispatcher_AndDisposeDropsQueuedLifecycleChanges()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                var names = new List<string>();
                vm.PropertyChanged += (s, e) => { Assert.IsTrue(dispatcher.IsDispatching); names.Add(e.PropertyName); };
                Begin(vm, dispatcher); vm.TeachingEnabled = true; dispatcher.Drain();
                CollectionAssert.Contains(names, nameof(vm.IsPracticeActive));
                CollectionAssert.Contains(names, nameof(vm.PracticeHasUsedHints));
                CollectionAssert.Contains(names, nameof(vm.IsIndependentPracticeEligible));
                CollectionAssert.Contains(names, nameof(vm.PracticeCompletion));
                var progress = vm.TeachingProgress;
                vm.RestartPracticeCommand.Execute(null); vm.TeachingEnabled = false; vm.Dispose(); dispatcher.Drain();
                Assert.AreSame(progress, vm.TeachingProgress); Assert.IsTrue(vm.TeachingEnabled);
                Assert.AreEqual(1, env.Loads); Assert.IsFalse(vm.BeginPracticeCommand.CanExecute(null));
            }
        }


        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CompletedPractice_CanChooseNextWithoutRelabellingResult_AndStartFresh(bool hints)
        {
            var dispatcher = new QueueDispatcher();
            using (var vm = Create(new MarketReplayLabOfflineTradingEnvironment(), dispatcher))
            {
                vm.TeachingEnabled = hints; dispatcher.Drain();
                Begin(vm, dispatcher); Draft(vm, dispatcher);
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                vm.CancelCommand.Execute(null); dispatcher.Drain();
                Assert.IsTrue(vm.TeachingProgress.IsCompleted);
                var progress = vm.TeachingProgress; var order = vm.SelectedOrder;
                string goal = vm.TeachingGoalText, count = vm.TeachingProgressText;
                string task = vm.PracticeTaskText;
                var completion = hints ? PracticeCompletionKind.Guided : PracticeCompletionKind.Independent;
                Assert.AreEqual(completion, vm.PracticeCompletion);
                vm.SelectedScenario = TutorialScenarioDefinition.ValidDraft; dispatcher.Drain();
                Assert.AreSame(TutorialScenarioDefinition.ValidDraft, vm.SelectedScenario);
                Assert.AreSame(progress, vm.TeachingProgress);
                Assert.AreSame(order, vm.SelectedOrder);
                Assert.AreEqual(goal, vm.TeachingGoalText);
                Assert.AreEqual(count, vm.TeachingProgressText);
                Assert.AreEqual(task, vm.PracticeTaskText);
                Assert.AreEqual(completion, vm.PracticeCompletion);
                Begin(vm, dispatcher);
                Assert.AreEqual(0, vm.Orders.Count);
                Assert.AreNotEqual(progress.Generation, vm.TeachingProgress.Generation);
                Assert.AreEqual(0, vm.TeachingProgress.CompletedStepCount);
                Draft(vm, dispatcher);
                Assert.IsTrue(vm.TeachingProgress.IsCompleted);
                vm.SelectedScenario = TutorialScenarioDefinition.SubmitOrder; dispatcher.Drain();
                Begin(vm, dispatcher); Draft(vm, dispatcher);
                Assert.IsFalse(vm.TeachingProgress.IsCompleted);
                vm.SendOrderCommand.Execute(null); dispatcher.Drain();
                Assert.IsTrue(vm.TeachingProgress.IsCompleted);
                Assert.AreEqual(completion, vm.PracticeCompletion);
            }
        }

        [TestMethod]
        public void FailedNextPractice_PreservesCompletedEvidence_AndOldReportCannotAffectRetry()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                vm.SelectedScenario = TutorialScenarioDefinition.ValidDraft; dispatcher.Drain();
                Begin(vm, dispatcher); var order = Draft(vm, dispatcher);
                var progress = vm.TeachingProgress; var sink = env.Capture();
                string goal = vm.TeachingGoalText;
                vm.SelectedScenario = TutorialScenarioDefinition.SubmitOrder; dispatcher.Drain();
                Assert.AreSame(TutorialScenarioDefinition.SubmitOrder, vm.SelectedScenario);
                Assert.IsTrue(vm.BeginPracticeCommand.CanExecute(null));
                env.FailLoad = true;
                vm.BeginPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreSame(order, vm.SelectedOrder); Assert.AreSame(progress, vm.TeachingProgress);
                Assert.AreEqual(goal, vm.TeachingGoalText);
                Assert.AreEqual(PracticeCompletionKind.Independent, vm.PracticeCompletion);
                Assert.AreEqual("load failed", vm.PracticeRestartErrorMessage);
                env.FailLoad = false;
                vm.BeginPracticeCommand.Execute(null);
                sink(Accepted()); dispatcher.Drain();
                var fresh = Draft(vm, dispatcher); sink(Accepted()); dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, fresh.Status);
                Assert.IsNull(vm.TeachingProgress.LastReport);
                Assert.AreEqual(1, vm.TeachingProgress.CompletedStepCount);
                Assert.AreEqual(PracticeCompletionKind.NotCompleted, vm.PracticeCompletion);
            }
        }

        [TestMethod]
        public void IncompletePractice_StaysLocked_AndRepeatRestartsCompletedScenarioNotNextSelection()
        {
            var dispatcher = new QueueDispatcher(); var env = new FakeEnvironment();
            using (var vm = Create(env, dispatcher))
            {
                vm.SelectedScenario = TutorialScenarioDefinition.ValidDraft; dispatcher.Drain();
                Begin(vm, dispatcher);
                vm.SelectedScenario = TutorialScenarioDefinition.SubmitOrder; dispatcher.Drain();
                Assert.AreSame(TutorialScenarioDefinition.ValidDraft, vm.SelectedScenario);
                Assert.IsFalse(vm.BeginPracticeCommand.CanExecute(null));
                Draft(vm, dispatcher);
                vm.SelectedScenario = TutorialScenarioDefinition.SubmitOrder; dispatcher.Drain();
                Assert.AreSame(TutorialScenarioDefinition.SubmitOrder, vm.SelectedScenario);
                vm.RestartPracticeCommand.Execute(null); dispatcher.Drain();
                Assert.AreSame(TutorialScenarioDefinition.ValidDraft, vm.SelectedScenario);
                Assert.AreEqual(0, vm.Orders.Count);
                Draft(vm, dispatcher);
                Assert.IsTrue(vm.TeachingProgress.IsCompleted);
            }
        }

        private static MainWindowViewModel Create(IOfflineTradingEnvironment env, QueueDispatcher dispatcher)
        {
            var vm = new MainWindowViewModel(env, dispatcher);
            vm.SelectedScenario = TutorialScenarioDefinition.PartialFillCancel;
            vm.ReplayCsvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Samples", "partial-fill-cancel.csv");
            dispatcher.Drain(); return vm;
        }
        private static void Begin(MainWindowViewModel vm, QueueDispatcher dispatcher)
        { Assert.IsTrue(vm.BeginPracticeCommand.CanExecute(null)); vm.BeginPracticeCommand.Execute(null); dispatcher.Drain(); }
        private static Order Draft(MainWindowViewModel vm, QueueDispatcher dispatcher)
        {
            vm.Symbol = "AAPL"; vm.PriceText = "100"; vm.QuantityText = "10"; vm.SelectedSide = OrderSide.Buy;
            vm.SubmitCommand.Execute(null); vm.SelectedOrder = vm.Orders[vm.Orders.Count - 1]; dispatcher.Drain();
            return vm.SelectedOrder;
        }
        private static OrderReport Accepted() => new OrderReport("TP-1", "CORE-1", OrderReportKind.Accepted,
            OrderStatus.Submitted, 10, 0, 0, 0, null, Time, 1);
        private sealed class QueueDispatcher : IUiDispatcher
        {
            private readonly Queue<Action> actions = new Queue<Action>();
            public bool IsDispatching { get; private set; }
            public void Post(Action action) { actions.Enqueue(action); }
            public void Drain()
            {
                int budget = 300;
                while (actions.Count > 0)
                {
                    Assert.IsTrue(budget-- > 0); IsDispatching = true;
                    try { actions.Dequeue()(); } finally { IsDispatching = false; }
                }
            }
        }
        private sealed class FakeEnvironment : IOfflineTradingEnvironment
        {
            public event EventHandler<OrderReportEventArgs> OrderReported;
            public int Loads; public bool FailLoad;
            public string LastLoadPath;
            public int Starts; public bool FailStart; public bool FailAdvance;
            public readonly List<TimeSpan> Advances = new List<TimeSpan>();
            public readonly List<SubmitLimitOrderCommand> Submits = new List<SubmitLimitOrderCommand>();
            public Action<OrderReport> Capture()
            { var sink = OrderReported; return report => sink?.Invoke(this, new OrderReportEventArgs(report)); }
            public void LoadReplay(string path) { Loads++; LastLoadPath = path; if (FailLoad) throw new IOException("load failed"); }
            public void StartReplay() { Starts++; if (FailStart) throw new InvalidOperationException("start failed"); }
            public ReplayAdvanceResult Advance(TimeSpan elapsed)
            { Advances.Add(elapsed); if (FailAdvance) throw new InvalidOperationException("advance failed");
                return new ReplayAdvanceResult(Time, 0, false, 0); }
            public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command)
            { Submits.Add(command); return new OrderCommandResult(command.ClientOrderId, "CORE-1", true, command.CommandSequence); }
            public OrderCommandResult CancelOrder(CancelOrderCommand command) =>
                new OrderCommandResult(command.ClientOrderId, command.CoreOrderId, true, command.CommandSequence);
        }
    }
}
