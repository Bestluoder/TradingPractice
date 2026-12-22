using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Models;
using TradingPractice.Core.Services;
using TradingPractice.Wpf.ViewModels;
using TradingPractice.Wpf.Localization;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace TradingPractice.Tests
{
    [TestClass]
    public class MainWindowViewModelTests
    {
        [TestInitialize]
        public void TestInitialize()
        {
            LocalizationManager.Current.ChangeCulture("en-US");
        }

        [TestMethod]
        public void Symbol_SetToDifferentValue_RaisesPropertyChangedForSymbol()
        {
            var viewModel = new MainWindowViewModel();
            string changedPropertyName = null;
            viewModel.PropertyChanged += (sender, args) =>
            {
                changedPropertyName = args.PropertyName;
            };

            viewModel.Symbol = "0050";

            Assert.AreEqual("Symbol", changedPropertyName);
        }

        [TestMethod]
        public void ClearCommand_ResetsInputsAndMessage_ButPreservesOrders()
        {
            var viewModel = new MainWindowViewModel
            {
                Symbol = "2330",
                SelectedSide = OrderSide.Sell,
                PriceText = "100",
                QuantityText = "10"
            };

            viewModel.SubmitCommand.Execute(null);

            int orderCountBeforeClear = viewModel.Orders.Count;
            var existingOrder = viewModel.Orders[0];
            int existingOrderIndex = 0;
            string existingOrderSymbol = existingOrder.Symbol;
            OrderSide existingOrderSide = existingOrder.Side;
            decimal existingOrderPrice = existingOrder.Price;
            long existingOrderQuantity = existingOrder.Quantity;
            OrderStatus existingOrderStatus = existingOrder.Status;

            viewModel.Symbol = "0050";
            viewModel.SelectedSide = (OrderSide)999;
            viewModel.PriceText = "200";
            viewModel.QuantityText = "20";

            Assert.IsTrue(viewModel.SubmitCommand.CanExecute(null));
            viewModel.SubmitCommand.Execute(null);

            Assert.AreEqual("Status: Side is invalid", viewModel.StatusMessage);

            viewModel.ClearCommand.Execute(null);

            Assert.AreEqual(string.Empty, viewModel.Symbol);
            Assert.AreEqual("0", viewModel.PriceText);
            Assert.AreEqual("0", viewModel.QuantityText);
            Assert.AreEqual(OrderSide.Buy, viewModel.SelectedSide);
            Assert.AreEqual(string.Empty, viewModel.StatusMessage);
            Assert.AreEqual(orderCountBeforeClear, viewModel.Orders.Count);
            Assert.AreSame(existingOrder, viewModel.Orders[existingOrderIndex]);
            Assert.AreEqual(existingOrderSymbol, existingOrder.Symbol);
            Assert.AreEqual(existingOrderSide, existingOrder.Side);
            Assert.AreEqual(existingOrderPrice, existingOrder.Price);
            Assert.AreEqual(existingOrderQuantity, existingOrder.Quantity);
            Assert.AreEqual(existingOrderStatus, existingOrder.Status);
        }

        [TestMethod]
        public void SubmitCommand_UndefinedSide_ShowsSideInvalidMessage()
        {
            var viewModel = new MainWindowViewModel
            {
                Symbol = "2330",
                SelectedSide = (OrderSide)999,
                PriceText = "100",
                QuantityText = "1000"
            };

            viewModel.SubmitCommand.Execute(null);

            Assert.AreEqual("Status: Side is invalid", viewModel.StatusMessage);
            Assert.AreEqual(0, viewModel.Orders.Count);
        }

        [TestMethod]
        public void SubmitCommand_ZeroPrice_ShowsPriceMustBePositiveMessage()
        {
            var viewModel = new MainWindowViewModel
            {
                Symbol = "2330",
                SelectedSide = OrderSide.Buy,
                PriceText = "0",
                QuantityText = "1000"
            };

            Assert.IsTrue(viewModel.SubmitCommand.CanExecute(null));
            viewModel.SubmitCommand.Execute(null);

            Assert.AreEqual("Status: Order price must be greater than zero", viewModel.StatusMessage);
            Assert.AreEqual(0, viewModel.Orders.Count);
        }

        [TestMethod]
        public void SubmitCommand_ZeroQuantity_ShowsQuantityMustBePositiveMessage()
        {
            var viewModel = new MainWindowViewModel
            {
                Symbol = "2330",
                SelectedSide = OrderSide.Buy,
                PriceText = "100",
                QuantityText = "0"
            };

            Assert.IsTrue(viewModel.SubmitCommand.CanExecute(null));
            viewModel.SubmitCommand.Execute(null);

            Assert.AreEqual("Status: Order quantity must be greater than zero", viewModel.StatusMessage);
            Assert.AreEqual(0, viewModel.Orders.Count);
        }

        [TestMethod]
        public void CancelCommand_NoSelectedOrder_CannotExecuteAndExecuteDoesNothing()
        {
            var viewModel = new MainWindowViewModel();

            Assert.IsFalse(viewModel.CancelCommand.CanExecute(null));

            viewModel.CancelCommand.Execute(null);

            Assert.AreEqual(0, viewModel.Orders.Count);
            Assert.IsNull(viewModel.SelectedOrder);
        }

        [DataTestMethod]
        [DataRow(OrderStatus.Submitted)]
        [DataRow(OrderStatus.PartiallyFilled)]
        [DataRow(OrderStatus.Filled)]
        [DataRow(OrderStatus.Rejected)]
        [DataRow(OrderStatus.Cancelled)]
        public void CancelCommand_NonPendingOrder_CannotExecuteAndDirectExecutePreservesOrder(
            OrderStatus status)
        {
            var viewModel = new MainWindowViewModel();
            Order order = CreateOrder(1, status);
            viewModel.Orders.Add(order);
            viewModel.SelectedOrder = order;

            Assert.IsFalse(viewModel.CancelCommand.CanExecute(null));

            viewModel.CancelCommand.Execute(null);

            Assert.AreEqual(status, order.Status);
            Assert.AreEqual(1, viewModel.Orders.Count);
            Assert.AreSame(order, viewModel.Orders[0]);
        }

        [TestMethod]
        public void CancelCommand_PendingOrder_CancelsAndPreservesCollectionAndOrderDetails()
        {
            var viewModel = new MainWindowViewModel();
            Order selectedOrder = CreateOrder(42, OrderStatus.Pending);
            Order otherOrder = CreateOrder(43, OrderStatus.Submitted);
            viewModel.Orders.Add(selectedOrder);
            viewModel.Orders.Add(otherOrder);
            viewModel.SelectedOrder = selectedOrder;
            bool canExecuteChangedRaised = false;
            viewModel.CancelCommand.CanExecuteChanged +=
                (sender, args) => canExecuteChangedRaised = true;

            Assert.IsTrue(viewModel.CancelCommand.CanExecute(null));

            viewModel.CancelCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Cancelled, selectedOrder.Status);
            Assert.IsFalse(viewModel.CancelCommand.CanExecute(null));
            Assert.IsFalse(viewModel.SendOrderCommand.CanExecute(null));
            Assert.IsTrue(canExecuteChangedRaised);
            Assert.AreEqual(2, viewModel.Orders.Count);
            Assert.AreSame(selectedOrder, viewModel.Orders[0]);
            Assert.AreSame(otherOrder, viewModel.Orders[1]);
            Assert.AreEqual(42, selectedOrder.OrderId);
            Assert.AreEqual(new DateTime(2026, 9, 14, 9, 30, 0), selectedOrder.CreatedAt);
            Assert.AreEqual("2330", selectedOrder.Symbol);
            Assert.AreEqual(OrderSide.Buy, selectedOrder.Side);
            Assert.AreEqual(100m, selectedOrder.Price);
            Assert.AreEqual(1000L, selectedOrder.Quantity);

            viewModel.CancelCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Cancelled, selectedOrder.Status);
            Assert.AreEqual(2, viewModel.Orders.Count);
            Assert.AreSame(selectedOrder, viewModel.Orders[0]);
            Assert.AreSame(otherOrder, viewModel.Orders[1]);
        }

        [TestMethod]
        public void SelectedOrder_Changed_RaisesCanExecuteChangedAndReevaluatesCommand()
        {
            var viewModel = new MainWindowViewModel();
            Order pendingOrder = CreateOrder(1, OrderStatus.Pending);
            Order filledOrder = CreateOrder(2, OrderStatus.Filled);
            bool canExecuteChangedRaised = false;
            viewModel.CancelCommand.CanExecuteChanged +=
                (sender, args) => canExecuteChangedRaised = true;

            viewModel.SelectedOrder = pendingOrder;

            Assert.IsTrue(canExecuteChangedRaised);
            Assert.IsTrue(viewModel.CancelCommand.CanExecute(null));

            canExecuteChangedRaised = false;
            viewModel.SelectedOrder = filledOrder;

            Assert.IsTrue(canExecuteChangedRaised);
            Assert.IsFalse(viewModel.CancelCommand.CanExecute(null));
        }

        [TestMethod]
        public void CancelCommand_StatusChange_RaisesPropertyChangedForStatus()
        {
            var viewModel = new MainWindowViewModel();
            Order order = CreateOrder(1, OrderStatus.Pending);
            INotifyPropertyChanged observableOrder = order as INotifyPropertyChanged;
            string changedPropertyName = null;
            Assert.IsNotNull(observableOrder);
            observableOrder.PropertyChanged +=
                (sender, args) => changedPropertyName = args.PropertyName;
            viewModel.Orders.Add(order);
            viewModel.SelectedOrder = order;

            viewModel.CancelCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Cancelled, order.Status);
            Assert.AreEqual(nameof(Order.Status), changedPropertyName);
        }

        [TestMethod]
        public void SendOrderCommand_NoSelectedOrder_CannotExecuteAndExecuteDoesNothing()
        {
            var viewModel = new MainWindowViewModel();

            Assert.IsFalse(viewModel.SendOrderCommand.CanExecute(null));

            viewModel.SendOrderCommand.Execute(null);

            Assert.AreEqual(0, viewModel.Orders.Count);
            Assert.IsNull(viewModel.SelectedOrder);
        }

        [DataTestMethod]
        [DataRow(OrderStatus.Submitted)]
        [DataRow(OrderStatus.PartiallyFilled)]
        [DataRow(OrderStatus.Filled)]
        [DataRow(OrderStatus.Rejected)]
        [DataRow(OrderStatus.Cancelled)]
        public void SendOrderCommand_NonPendingOrder_CannotExecuteAndDirectExecutePreservesOrder(
            OrderStatus status)
        {
            var viewModel = new MainWindowViewModel();
            Order order = CreateOrder(1, status);
            viewModel.Orders.Add(order);
            viewModel.SelectedOrder = order;

            Assert.IsFalse(viewModel.SendOrderCommand.CanExecute(null));

            viewModel.SendOrderCommand.Execute(null);

            Assert.AreEqual(status, order.Status);
            Assert.AreEqual(1, viewModel.Orders.Count);
            Assert.AreSame(order, viewModel.Orders[0]);
        }

        [TestMethod]
        public void SendOrderCommand_PendingOrder_SubmitsAndPreservesCollection()
        {
            var viewModel = new MainWindowViewModel();
            Order selectedOrder = CreateOrder(42, OrderStatus.Pending);
            Order otherOrder = CreateOrder(43, OrderStatus.Cancelled);
            viewModel.Orders.Add(selectedOrder);
            viewModel.Orders.Add(otherOrder);
            viewModel.SelectedOrder = selectedOrder;
            bool sendCanExecuteChangedRaised = false;
            bool cancelCanExecuteChangedRaised = false;
            string changedPropertyName = null;
            viewModel.SendOrderCommand.CanExecuteChanged +=
                (sender, args) => sendCanExecuteChangedRaised = true;
            viewModel.CancelCommand.CanExecuteChanged +=
                (sender, args) => cancelCanExecuteChangedRaised = true;
            selectedOrder.PropertyChanged +=
                (sender, args) => changedPropertyName = args.PropertyName;

            Assert.IsTrue(viewModel.SendOrderCommand.CanExecute(null));
            Assert.IsTrue(viewModel.CancelCommand.CanExecute(null));

            viewModel.SendOrderCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Submitted, selectedOrder.Status);
            Assert.IsFalse(viewModel.SendOrderCommand.CanExecute(null));
            Assert.IsFalse(viewModel.CancelCommand.CanExecute(null));
            Assert.IsTrue(sendCanExecuteChangedRaised);
            Assert.IsTrue(cancelCanExecuteChangedRaised);
            Assert.AreEqual(nameof(Order.Status), changedPropertyName);
            Assert.AreEqual(2, viewModel.Orders.Count);
            Assert.AreSame(selectedOrder, viewModel.Orders[0]);
            Assert.AreSame(otherOrder, viewModel.Orders[1]);

            viewModel.SendOrderCommand.Execute(null);

            Assert.AreEqual(OrderStatus.Submitted, selectedOrder.Status);
            Assert.AreEqual(2, viewModel.Orders.Count);
            Assert.AreSame(selectedOrder, viewModel.Orders[0]);
            Assert.AreSame(otherOrder, viewModel.Orders[1]);
        }

        [TestMethod]
        public void SelectedOrder_Changed_RaisesSendCanExecuteChangedAndReevaluatesCommand()
        {
            var viewModel = new MainWindowViewModel();
            Order pendingOrder = CreateOrder(1, OrderStatus.Pending);
            Order filledOrder = CreateOrder(2, OrderStatus.Filled);
            bool canExecuteChangedRaised = false;
            viewModel.SendOrderCommand.CanExecuteChanged +=
                (sender, args) => canExecuteChangedRaised = true;

            viewModel.SelectedOrder = pendingOrder;

            Assert.IsTrue(canExecuteChangedRaised);
            Assert.IsTrue(viewModel.SendOrderCommand.CanExecute(null));

            canExecuteChangedRaised = false;
            viewModel.SelectedOrder = filledOrder;

            Assert.IsTrue(canExecuteChangedRaised);
            Assert.IsFalse(viewModel.SendOrderCommand.CanExecute(null));
        }

        private static Order CreateOrder(int orderId, OrderStatus status)
        {
            return new Order
            {
                OrderId = orderId,
                CreatedAt = new DateTime(2026, 9, 14, 9, 30, 0),
                Symbol = "2330",
                Side = OrderSide.Buy,
                Price = 100m,
                Quantity = 1000,
                Status = status
            };
        }
    }
}
