using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.ViewModels;

namespace TradingPractice.Tests
{
    [TestClass]
    public class OfflineTradingViewModelTests
    {
        [TestMethod]
        public void SendFillCancel_WaitsForReportsAndKeepsCommandAndEventSequencesSeparate()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Submits.Count);
                SubmitLimitOrderCommand command = environment.Submits[0];
                Assert.AreEqual("TP-1", command.ClientOrderId);
                Assert.AreEqual("AAPL", command.Symbol);
                Assert.AreEqual(OrderSide.Buy, command.Side);
                Assert.AreEqual(100m, command.LimitPrice);
                Assert.AreEqual(10L, command.OriginalQuantity);
                Assert.AreEqual(1L, command.CommandSequence);
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.IsNull(order.CoreOrderId);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                Assert.IsFalse(vm.CancelCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null);
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Submits.Count);
                Assert.AreEqual(0, environment.Cancels.Count);

                int commandNotifications = 0;
                vm.SendOrderCommand.CanExecuteChanged += (s, e) =>
                {
                    Assert.IsTrue(dispatcher.IsDispatching);
                    commandNotifications++;
                };
                vm.CancelCommand.CanExecuteChanged += (s, e) => Assert.IsTrue(dispatcher.IsDispatching);
                order.PropertyChanged += (s, e) => Assert.IsTrue(dispatcher.IsDispatching);
                environment.Emit(Accepted());
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.AreEqual(0, commandNotifications);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual(10L, order.ActiveRemainingQuantity);
                Assert.AreEqual(1L, order.LastAppliedEventSequence);
                Assert.IsTrue(vm.CancelCommand.CanExecute(null));
                Assert.IsTrue(commandNotifications > 0);

                environment.Emit(Fill());
                Assert.AreEqual(0L, order.FilledQuantity);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(6L, order.ActiveRemainingQuantity);
                Assert.AreEqual(2L, order.LastAppliedEventSequence);
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Cancels.Count);
                Assert.AreEqual("TP-1", environment.Cancels[0].ClientOrderId);
                Assert.AreEqual("CORE-1", environment.Cancels[0].CoreOrderId);
                Assert.AreEqual(2L, environment.Cancels[0].CommandSequence);
                Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
                Assert.IsFalse(vm.CancelCommand.CanExecute(null));
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Cancels.Count);

                environment.Emit(Cancelled());
                Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                Assert.AreEqual(10L, order.Quantity);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.CancelledQuantity);
                Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity);
                Assert.AreEqual(3L, order.LastAppliedEventSequence);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                Assert.IsFalse(vm.CancelCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null);
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Submits.Count);
                Assert.AreEqual(1, environment.Cancels.Count);
            }
        }

        [TestMethod]
        public void PendingCancel_IsLocalAndDispatchedWithoutConsumingCommandSequence()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                order.PropertyChanged += (s, e) => Assert.IsTrue(dispatcher.IsDispatching);
                vm.CancelCommand.Execute(null);
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                Assert.AreEqual(10L, order.CancelledQuantity);
                Assert.AreEqual(10L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity);
                Assert.AreEqual(0, environment.Submits.Count);
                Assert.AreEqual(0, environment.Cancels.Count);
                AddOrder(vm, 2);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1L, environment.Submits[0].CommandSequence);
            }
        }

        [TestMethod]
        public void ImmediateRejections_UnlockRetryAndConsumeSequencesWithoutChangingOrder()
        {
            var environment = new FakeEnvironment { RejectSubmit = true };
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                environment.RejectSubmit = false;
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1L, environment.Submits[0].CommandSequence);
                Assert.AreEqual(2L, environment.Submits[1].CommandSequence);
                environment.Emit(Accepted());
                environment.Emit(Fill());
                dispatcher.Drain();
                environment.RejectCancel = true;
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(0L, order.CancelledQuantity);
                Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(6L, order.ActiveRemainingQuantity);
                Assert.IsTrue(vm.CancelCommand.CanExecute(null));
                Assert.AreEqual(3L, environment.Cancels[0].CommandSequence);
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(4L, environment.Cancels[1].CommandSequence);
                Assert.AreEqual(2L, order.LastAppliedEventSequence);
                StringAssert.Contains(vm.StatusMessage, "CANCEL_DENIED");
            }
        }

        [TestMethod]
        public void RejectedReport_IsAppliedBeforeRejectedCommandCompletion()
        {
            var environment = new FakeEnvironment { RejectSubmit = true };
            environment.OnSubmit = () => environment.Emit(new OrderReport("TP-1", null,
                OrderReportKind.Rejected, OrderStatus.Rejected, 10, 0, 0, 0, null, null, 1,
                "SUBMIT_DENIED", "Rejected"));
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Rejected, order.Status);
                Assert.AreEqual(1L, order.LastAppliedEventSequence);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                Assert.IsFalse(vm.CancelCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null);
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Submits.Count);
                Assert.AreEqual(0, environment.Cancels.Count);
            }
        }

        [TestMethod]
        public void InvalidReports_DoNotChangeOrdersOrReleasePendingOperations()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                environment.Emit(Accepted("tp-1"));
                environment.Emit(Accepted("TP-99"));
                environment.Emit(Accepted(quantity: 11));
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                environment.Emit(Accepted());
                environment.Emit(Fill());
                dispatcher.Drain();
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                int notifications = 0;
                order.PropertyChanged += (s, e) => notifications++;
                vm.CancelCommand.CanExecuteChanged += (s, e) => notifications++;
                environment.Emit(Accepted());
                environment.Emit(Fill());
                environment.Emit(Cancelled(coreId: "core-1"));
                environment.Emit(Cancelled(quantity: 11));
                dispatcher.Drain();
                Assert.AreEqual(0, notifications);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.ActiveRemainingQuantity);
                Assert.AreEqual(2L, order.LastAppliedEventSequence);
                Assert.IsFalse(vm.CancelCommand.CanExecute(null));
            }
        }

        [TestMethod]
        public void SynchronousReports_AreQueuedAndCannotReenterEnvironment()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                environment.OnSubmit = () =>
                {
                    environment.Emit(Accepted());
                    Assert.AreEqual(OrderStatus.Pending, order.Status);
                };
                environment.OnCancel = () => environment.Emit(new OrderReport("TP-1", "CORE-1",
                    OrderReportKind.Cancelled, OrderStatus.Cancelled, 10, 0, 0, 10, null, null, 2));
                vm.CancelCommand.CanExecuteChanged += (s, e) =>
                {
                    if (vm.CancelCommand.CanExecute(null)) vm.CancelCommand.Execute(null);
                };
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                Assert.AreEqual(1, environment.Submits.Count);
                Assert.AreEqual(1, environment.Cancels.Count);
                Assert.AreEqual(2L, environment.Cancels[0].CommandSequence);
                Assert.IsFalse(environment.WasReentered);
            }
        }

        [TestMethod]
        public void Reports_FindOrderAtDispatchTimeNotBySelection_AndFilledIsTerminal()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                Order other = AddOrder(vm, 2);
                environment.Emit(Accepted());
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual(OrderStatus.Pending, other.Status);
                environment.Emit(new OrderReport("TP-1", "CORE-1", OrderReportKind.Fill,
                    OrderStatus.Filled, 10, 10, 10, 0, 100m, null, 2));
                dispatcher.Drain();
                vm.SelectedOrder = order;
                Assert.IsFalse(vm.CancelCommand.CanExecute(null));
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                vm.CancelCommand.Execute(null);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(0, environment.Cancels.Count);
                Assert.AreEqual(0, environment.Submits.Count);
                environment.Emit(Accepted("TP-2"));
                vm.Orders.Remove(other);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, other.Status);
            }
        }

        [TestMethod]
        public void EachInstance_StartsAtOne_AndDisposeUnsubscribesAndIgnoresQueuedReports()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            var vm = CreateLoadedViewModel(environment, dispatcher);
            Order order = AddOrder(vm);
            vm.SendOrderCommand.Execute(null);
            dispatcher.Drain();
            environment.Emit(Accepted());
            vm.Dispose();
            dispatcher.Drain();
            environment.Emit(Fill());
            Assert.AreEqual(0, dispatcher.Count);
            Assert.AreEqual(OrderStatus.Pending, order.Status);
            using (var other = CreateLoadedViewModel(environment, dispatcher))
            {
                AddOrder(other);
                other.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1L, environment.Submits[0].CommandSequence);
                Assert.AreEqual(1L, environment.Submits[1].CommandSequence);
            }
        }

        [TestMethod]
        public void EnvironmentLifecycleError_ReleasesPendingAndNextAttemptUsesNextSequence()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            environment.OnSubmit = () => { throw new InvalidOperationException("Replay not loaded"); };
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(OrderStatus.Pending, order.Status);
                Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                Assert.AreEqual("Replay not loaded", vm.StatusMessage);
                environment.OnSubmit = null;
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1L, environment.Submits[0].CommandSequence);
                Assert.AreEqual(2L, environment.Submits[1].CommandSequence);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
            }
        }

        [TestMethod]
        public void Replay_LocalModeAndInvalidLoad_AreDisabledAndDefensivelyIgnored()
        {
            using (var local = new MainWindowViewModel())
            {
                local.ReplayCsvPath = "sample.csv";
                Assert.IsFalse(local.LoadReplayCommand.CanExecute(null));
                Assert.IsFalse(local.StartReplayCommand.CanExecute(null));
                Assert.IsFalse(local.AdvanceReplayCommand.CanExecute(null));
                local.LoadReplayCommand.Execute(null);
                local.StartReplayCommand.Execute(null);
                local.AdvanceReplayCommand.Execute(null);
                Assert.IsFalse(local.IsReplayLoaded);
            }
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = new MainWindowViewModel(environment, dispatcher))
            {
                vm.ReplayCsvPath = "  ";
                dispatcher.Drain();
                Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
                vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(0, environment.Loads.Count);
                vm.ReplayCsvPath = "sample.csv";
                dispatcher.Drain();
                Assert.IsTrue(vm.LoadReplayCommand.CanExecute(null));
                Order order = AddOrder(vm);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null);
                vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
                Assert.AreEqual(0, environment.Submits.Count);
                Assert.AreEqual(0, environment.Loads.Count);
                Assert.AreEqual(OrderStatus.Pending, order.Status);
            }
        }

        [TestMethod]
        public void Replay_LoadAcceptStartAdvance_UsesZeroThenOneSecondAndCompletionResult()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = new MainWindowViewModel(environment, dispatcher))
            {
                var notifications = new List<string>();
                vm.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName.StartsWith("Replay", StringComparison.Ordinal)
                        || e.PropertyName.StartsWith("IsReplay", StringComparison.Ordinal))
                    {
                        Assert.IsTrue(dispatcher.IsDispatching);
                        notifications.Add(e.PropertyName);
                    }
                };
                vm.LoadReplayCommand.CanExecuteChanged += (s, e) => Assert.IsTrue(dispatcher.IsDispatching);
                vm.StartReplayCommand.CanExecuteChanged += (s, e) => Assert.IsTrue(dispatcher.IsDispatching);
                vm.AdvanceReplayCommand.CanExecuteChanged += (s, e) => Assert.IsTrue(dispatcher.IsDispatching);
                vm.ReplayCsvPath = "sample.csv";
                vm.LoadReplayCommand.Execute(null);
                Assert.IsFalse(vm.IsReplayLoaded);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.AreEqual("sample.csv", environment.Loads[0]);
                Assert.IsFalse(vm.IsReplayStarted);
                Assert.IsFalse(vm.IsReplayCompleted);
                Assert.IsNull(vm.ReplayVirtualTimeUtc);
                Assert.IsFalse(vm.StartReplayCommand.CanExecute(null));
                Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
                vm.Symbol = "AAPL";
                vm.PriceText = "100";
                vm.QuantityText = "10";
                vm.SubmitCommand.Execute(null);
                Order order = vm.Orders[0];
                vm.SelectedOrder = order;
                Assert.IsTrue(vm.SendOrderCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsFalse(vm.StartReplayCommand.CanExecute(null));
                vm.StartReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(0, environment.StartCount);
                environment.Emit(Accepted());
                Assert.IsFalse(vm.StartReplayCommand.CanExecute(null));
                dispatcher.Drain();
                Assert.IsTrue(vm.StartReplayCommand.CanExecute(null));
                vm.StartReplayCommand.Execute(null);
                vm.StartReplayCommand.Execute(null);
                Assert.IsFalse(vm.IsReplayStarted);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayStarted);
                Assert.AreEqual(1, environment.StartCount);
                AddOrder(vm, 2);
                Assert.IsFalse(vm.SendOrderCommand.CanExecute(null));
                vm.SendOrderCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(1, environment.Submits.Count);

                var firstTime = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);
                vm.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(vm.ReplayVirtualTimeUtc)
                        && vm.ReplayVirtualTimeUtc == firstTime)
                    {
                        Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
                        Assert.AreEqual(4L, order.FilledQuantity);
                    }
                    if (e.PropertyName == nameof(vm.IsReplayCompleted) && vm.IsReplayCompleted)
                    {
                        Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                        Assert.AreEqual(0L, order.ActiveRemainingQuantity);
                    }
                };
                environment.NextAdvanceResult = new ReplayAdvanceResult(firstTime, 1, false, 2);
                environment.OnAdvance = () => environment.Emit(Fill());
                vm.ReplayAdvanceMilliseconds = 0;
                vm.AdvanceReplayCommand.Execute(null);
                Assert.IsNull(vm.ReplayVirtualTimeUtc);
                dispatcher.Drain();
                Assert.AreEqual(TimeSpan.Zero, environment.Advances[0]);
                Assert.AreEqual((DateTimeOffset?)firstTime, vm.ReplayVirtualTimeUtc);
                Assert.IsFalse(vm.IsReplayCompleted);
                Assert.AreEqual(4L, order.FilledQuantity);
                vm.SelectedOrder = order;
                environment.OnCancel = () => environment.Emit(Cancelled());
                vm.CancelCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(2L, environment.Cancels[0].CommandSequence);
                environment.OnAdvance = null;
                var secondTime = new DateTimeOffset(2026, 9, 14, 1, 30, 1, TimeSpan.Zero);
                environment.NextAdvanceResult = new ReplayAdvanceResult(secondTime, 1, true, 3);
                vm.ReplayAdvanceMilliseconds = 1000;
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(TimeSpan.FromSeconds(1), environment.Advances[1]);
                Assert.AreEqual((DateTimeOffset?)secondTime, vm.ReplayVirtualTimeUtc);
                Assert.IsTrue(vm.IsReplayCompleted);
                Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(2, environment.Advances.Count);
                Assert.AreEqual(10L, order.Quantity);
                Assert.AreEqual(4L, order.FilledQuantity);
                Assert.AreEqual(6L, order.CancelledQuantity);
                Assert.AreEqual(6L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity);
                Assert.AreEqual(3L, order.LastAppliedEventSequence);
                foreach (string name in new[] { "ReplayCsvPath", "ReplayAdvanceMilliseconds",
                    "IsReplayLoaded", "IsReplayStarted", "IsReplayCompleted", "ReplayVirtualTimeUtc" })
                    CollectionAssert.Contains(notifications, name);
            }
        }

        [TestMethod]
        public void Replay_FailuresPreserveLastSuccessfulStateAndExposeErrors()
        {
            var environment = new FakeEnvironment { LoadError = new System.IO.IOException("load failed") };
            var dispatcher = new FakeDispatcher();
            using (var vm = new MainWindowViewModel(environment, dispatcher))
            {
                vm.ReplayCsvPath = "sample.csv";
                vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsFalse(vm.IsReplayLoaded);
                Assert.IsFalse(vm.IsReplayStarted);
                Assert.IsFalse(vm.IsReplayCompleted);
                Assert.IsNull(vm.ReplayVirtualTimeUtc);
                Assert.AreEqual("load failed", vm.ReplayErrorMessage);
                environment.LoadError = null;
                vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.AreEqual(string.Empty, vm.ReplayErrorMessage);
                environment.LoadError = new FormatException("bad CSV");
                vm.LoadReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.IsFalse(vm.IsReplayStarted);
                Assert.AreEqual("bad CSV", vm.ReplayErrorMessage);
                AddOrder(vm);
                environment.Emit(Accepted());
                dispatcher.Drain();
                environment.StartError = new InvalidOperationException("start failed");
                vm.StartReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.IsFalse(vm.IsReplayStarted);
                Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
                Assert.AreEqual("start failed", vm.ReplayErrorMessage);
                environment.StartError = null;
                vm.StartReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayStarted);
                Assert.AreEqual(string.Empty, vm.ReplayErrorMessage);
                var time = new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);
                environment.NextAdvanceResult = new ReplayAdvanceResult(time, 1, false, 1);
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                environment.AdvanceError = new OverflowException("advance failed");
                vm.ReplayAdvanceMilliseconds = 1000;
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.IsTrue(vm.IsReplayLoaded);
                Assert.IsTrue(vm.IsReplayStarted);
                Assert.IsFalse(vm.IsReplayCompleted);
                Assert.AreEqual((DateTimeOffset?)time, vm.ReplayVirtualTimeUtc);
                Assert.AreEqual("advance failed", vm.ReplayErrorMessage);
                Assert.AreEqual("advance failed", vm.StatusMessage);
                Assert.IsTrue(vm.AdvanceReplayCommand.CanExecute(null));
            }
        }

        [DataTestMethod]
        [DataRow(-1d)]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        [DataRow(double.MaxValue)]
        public void Replay_InvalidMilliseconds_CannotAdvance(double milliseconds)
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            using (var vm = CreateLoadedViewModel(environment, dispatcher))
            {
                Order order = AddOrder(vm);
                order.TrySubmit();
                Assert.IsFalse(vm.StartReplayCommand.CanExecute(null));
                environment.Emit(Accepted());
                dispatcher.Drain();
                vm.StartReplayCommand.Execute(null);
                dispatcher.Drain();
                vm.ReplayAdvanceMilliseconds = milliseconds;
                dispatcher.Drain();
                Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
                vm.AdvanceReplayCommand.Execute(null);
                dispatcher.Drain();
                Assert.AreEqual(0, environment.Advances.Count);
                Assert.IsFalse(vm.IsReplayCompleted);
            }
        }

        [TestMethod]
        public void Replay_CollectionChangesAndDispose_RefreshOrDisableCommandsThroughDispatcher()
        {
            var environment = new FakeEnvironment();
            var dispatcher = new FakeDispatcher();
            var vm = CreateLoadedViewModel(environment, dispatcher);
            int loadNotifications = 0;
            vm.LoadReplayCommand.CanExecuteChanged += (s, e) =>
            {
                Assert.IsTrue(dispatcher.IsDispatching);
                loadNotifications++;
            };
            AddOrder(vm);
            Assert.AreEqual(0, loadNotifications);
            dispatcher.Drain();
            Assert.IsTrue(loadNotifications > 0);
            Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
            vm.Orders.Clear();
            dispatcher.Drain();
            Assert.IsTrue(vm.LoadReplayCommand.CanExecute(null));
            vm.LoadReplayCommand.Execute(null);
            vm.Dispose();
            dispatcher.Drain();
            Assert.AreEqual(1, environment.Loads.Count);
            Assert.IsFalse(vm.LoadReplayCommand.CanExecute(null));
            Assert.IsFalse(vm.StartReplayCommand.CanExecute(null));
            Assert.IsFalse(vm.AdvanceReplayCommand.CanExecute(null));
            vm.Orders.Add(new Order());
            Assert.AreEqual(0, dispatcher.Count);
        }

        private static MainWindowViewModel CreateLoadedViewModel(FakeEnvironment environment,
            FakeDispatcher dispatcher)
        {
            var vm = new MainWindowViewModel(environment, dispatcher);
            vm.ReplayCsvPath = "sample.csv";
            vm.LoadReplayCommand.Execute(null);
            dispatcher.Drain();
            Assert.IsTrue(vm.IsReplayLoaded);
            return vm;
        }

        private static Order AddOrder(MainWindowViewModel vm, int id = 1)
        {
            var order = new Order { OrderId = id, Symbol = "AAPL", Side = OrderSide.Buy,
                Price = 100m, Quantity = 10 };
            vm.Orders.Add(order);
            vm.SelectedOrder = order;
            return order;
        }

        private static OrderReport Accepted(string id = "TP-1", long quantity = 10)
        {
            return new OrderReport(id, "CORE-1", OrderReportKind.Accepted,
                OrderStatus.Submitted, quantity, 0, 0, 0, null, null, 1);
        }

        private static OrderReport Fill()
        {
            return new OrderReport("TP-1", "CORE-1", OrderReportKind.Fill,
                OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m,
                new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero), 2);
        }

        private static OrderReport Cancelled(string coreId = "CORE-1", long quantity = 10)
        {
            return new OrderReport("TP-1", coreId, OrderReportKind.Cancelled,
                OrderStatus.Cancelled, quantity, 0, 4, quantity == 10 ? 6 : 7, null, null, 3);
        }

        private sealed class FakeDispatcher : IUiDispatcher
        {
            private readonly Queue<Action> _actions = new Queue<Action>();
            public bool IsDispatching { get; private set; }
            public int Count => _actions.Count;
            public void Post(Action action) { _actions.Enqueue(action); }
            public void Drain()
            {
                IsDispatching = true;
                try
                {
                    int limit = 100;
                    while (_actions.Count > 0)
                    {
                        Assert.IsTrue(limit-- > 0, "Unexpected dispatch loop.");
                        _actions.Dequeue()();
                    }
                }
                finally { IsDispatching = false; }
            }
        }

        private sealed class FakeEnvironment : IOfflineTradingEnvironment
        {
            public event EventHandler<OrderReportEventArgs> OrderReported;
            public readonly List<SubmitLimitOrderCommand> Submits = new List<SubmitLimitOrderCommand>();
            public readonly List<CancelOrderCommand> Cancels = new List<CancelOrderCommand>();
            public bool RejectSubmit;
            public bool RejectCancel;
            public Action OnSubmit;
            public Action OnCancel;
            public Action OnAdvance;
            public Exception LoadError;
            public Exception StartError;
            public Exception AdvanceError;
            public readonly List<string> Loads = new List<string>();
            public readonly List<TimeSpan> Advances = new List<TimeSpan>();
            public int StartCount;
            public ReplayAdvanceResult NextAdvanceResult = new ReplayAdvanceResult(null, 0, false, 0);
            private bool _inCall;
            public bool WasReentered;
            public void Emit(OrderReport report) { OrderReported?.Invoke(this, new OrderReportEventArgs(report)); }
            public OrderCommandResult SubmitLimitOrder(SubmitLimitOrderCommand command)
            {
                WasReentered |= _inCall;
                _inCall = true;
                try
                {
                    Submits.Add(command);
                    OnSubmit?.Invoke();
                    return new OrderCommandResult(command.ClientOrderId, "CORE-1", !RejectSubmit,
                        command.CommandSequence, RejectSubmit ? "SUBMIT_DENIED" : null,
                        RejectSubmit ? "Submit denied" : null);
                }
                finally { _inCall = false; }
            }
            public OrderCommandResult CancelOrder(CancelOrderCommand command)
            {
                WasReentered |= _inCall;
                _inCall = true;
                try
                {
                    Cancels.Add(command);
                    OnCancel?.Invoke();
                    return new OrderCommandResult(command.ClientOrderId, command.CoreOrderId, !RejectCancel,
                        command.CommandSequence, RejectCancel ? "CANCEL_DENIED" : null,
                        RejectCancel ? "Cancel denied" : null);
                }
                finally { _inCall = false; }
            }
            public void LoadReplay(string path)
            {
                Loads.Add(path);
                if (LoadError != null) throw LoadError;
            }
            public void StartReplay()
            {
                StartCount++;
                if (StartError != null) throw StartError;
            }
            public ReplayAdvanceResult Advance(TimeSpan elapsed)
            {
                Advances.Add(elapsed);
                if (AdvanceError != null) throw AdvanceError;
                OnAdvance?.Invoke();
                return NextAdvanceResult;
            }
        }
    }
}
