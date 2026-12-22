using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Models;
using TradingPractice.Core.Validation;
using System;

namespace TradingPractice.Tests
{
    [TestClass]
    public class OrderValidatorTests
    {
        private OrderValidator _validator;

        [TestInitialize]
        public void TestInitialize()
        {
            _validator = new OrderValidator();
        }

        [TestMethod]
        public void Validate_ValidRequest_ReturnsNone()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();

            // Act
            OrderValidationError actual =
                _validator.Validate(request);

            // Assert
            Assert.AreEqual(
                OrderValidationError.None,
                actual);
        }

        [TestMethod]
        public void Validate_ValidSellRequest_ReturnsNone()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Side = OrderSide.Sell;

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.None, actual);
        }

        [TestMethod]
        public void Validate_BlankSymbol_ReturnsSymbolRequired()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Symbol = string.Empty;

            // TODO：將 Symbol 改成只包含空白的字串

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            // TODO：確認結果是 SymbolRequired
            Assert.AreEqual(OrderValidationError.SymbolRequired, actual);

        }

        [TestMethod]
        public void Validate_WhitespaceOnlySymbol_ReturnsSymbolRequired()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Symbol = "   ";

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.SymbolRequired, actual);
        }

        [TestMethod]
        public void Validate_NullSymbol_ReturnsSymbolRequired()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Symbol = null;

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.SymbolRequired, actual);
        }

        [TestMethod]
        public void Validate_MultipleInvalidFieldsWithBlankSymbol_ReturnsSymbolRequired()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Symbol = "   ";
            request.Price = 0m;
            request.Quantity = 0;
            request.Side = (OrderSide)999;

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.SymbolRequired, actual);
        }

        [TestMethod]
        public void Validate_MultipleInvalidFieldsWithNegativePrice_ReturnsPriceMustBePositive()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Price = -1m;
            request.Quantity = 0;
            request.Side = (OrderSide)999;

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.PriceMustBePositive, actual);
        }

        [TestMethod]
        public void Validate_MultipleInvalidFieldsWithNegativeQuantity_ReturnsQuantityMustBePositive()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Price = 100m;
            request.Quantity = -1;
            request.Side = (OrderSide)999;

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.QuantityMustBePositive, actual);
        }

        [TestMethod]
        public void Validate_UndefinedSide_ReturnsSideInvalid()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();
            request.Side = (OrderSide)999;

            // Act
            OrderValidationError actual = _validator.Validate(request);

            // Assert
            Assert.AreEqual(OrderValidationError.SideInvalid, actual);
        }

        [TestMethod]
        public void Validate_ZeroPrice_ReturnsPriceMustBePositive()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();

            // TODO：將 Price 改成 decimal 的 0
            request.Price = 0m;

            // Act
            OrderValidationError actual =
                _validator.Validate(request);

            // Assert
            // TODO：確認結果是 PriceMustBePositive
            Assert.AreEqual(OrderValidationError.PriceMustBePositive, actual);
        }
        [TestMethod]
        public void Validate_ZeroQuantity_ReturnsQuantityMustBePositive()
        {
            // Arrange
            SubmitOrderRequest request = CreateValidRequest();

            request.Quantity = 0;
            // TODO：將 Quantity 改成 0

            // Act
            OrderValidationError actual =
                _validator.Validate(request);

            // Assert
            // TODO：確認結果是 QuantityMustBePositive
            Assert.AreEqual(OrderValidationError.QuantityMustBePositive, actual);
        }

        private static SubmitOrderRequest CreateValidRequest()
        {
            return new SubmitOrderRequest
            {
                Symbol = "2330",
                Side = OrderSide.Buy,
                Price = 100m,
                Quantity = 1000
            };
        }
    }

    [TestClass]
    public class OrderCancellationTests
    {
        [TestMethod]
        public void TryCancel_Pending_ReturnsTrueAndSetsStatusToCancelled()
        {
            Order order = CreateOrder(OrderStatus.Pending);

            bool result = order.TryCancel();

            Assert.IsTrue(result);
            Assert.AreEqual(OrderStatus.Cancelled, order.Status);
        }

        [TestMethod]
        public void TryCancel_CalledTwice_ReturnsFalseAndRemainsCancelled()
        {
            Order order = CreateOrder(OrderStatus.Pending);
            Assert.IsTrue(order.TryCancel());

            bool result = order.TryCancel();

            Assert.IsFalse(result);
            Assert.AreEqual(OrderStatus.Cancelled, order.Status);
        }

        [DataTestMethod]
        [DataRow(OrderStatus.Submitted)]
        [DataRow(OrderStatus.PartiallyFilled)]
        [DataRow(OrderStatus.Filled)]
        [DataRow(OrderStatus.Rejected)]
        [DataRow(OrderStatus.Cancelled)]
        public void TryCancel_NonPendingStatus_ReturnsFalseAndPreservesStatus(OrderStatus status)
        {
            Order order = CreateOrder(status);

            bool result = order.TryCancel();

            Assert.IsFalse(result);
            Assert.AreEqual(status, order.Status);
        }

        [TestMethod]
        public void TryCancel_UndefinedStatus_ReturnsFalseAndPreservesUndefinedValue()
        {
            OrderStatus undefinedStatus = (OrderStatus)999;
            Order order = CreateOrder(undefinedStatus);

            bool result = order.TryCancel();

            Assert.IsFalse(result);
            Assert.AreEqual(undefinedStatus, order.Status);
        }

        [TestMethod]
        public void TryCancel_Pending_PreservesAllOtherOrderFields()
        {
            DateTime createdAt = new DateTime(2026, 9, 12, 4, 30, 0, DateTimeKind.Local);
            Order order = new Order
            {
                OrderId = 42,
                CreatedAt = createdAt,
                Symbol = "2330",
                Side = OrderSide.Sell,
                Price = 987.5m,
                Quantity = 3000,
                Status = OrderStatus.Pending
            };

            bool result = order.TryCancel();

            Assert.IsTrue(result);
            Assert.AreEqual(OrderStatus.Cancelled, order.Status);
            Assert.AreEqual(42, order.OrderId);
            Assert.AreEqual(createdAt, order.CreatedAt);
            Assert.AreEqual("2330", order.Symbol);
            Assert.AreEqual(OrderSide.Sell, order.Side);
            Assert.AreEqual(987.5m, order.Price);
            Assert.AreEqual(3000L, order.Quantity);
        }

        private static Order CreateOrder(OrderStatus status)
        {
            return new Order
            {
                OrderId = 1,
                CreatedAt = new DateTime(2026, 9, 12),
                Symbol = "0050",
                Side = OrderSide.Buy,
                Price = 100m,
                Quantity = 10,
                Status = status
            };
        }
    }

    [TestClass]
    public class OrderSubmissionTests
    {
        [TestMethod]
        public void TrySubmit_Pending_ReturnsTrueAndSetsStatusToSubmitted()
        {
            Order order = CreateOrder(OrderStatus.Pending);
            string changedPropertyName = null;
            order.PropertyChanged +=
                (sender, args) => changedPropertyName = args.PropertyName;

            bool result = order.TrySubmit();

            Assert.IsTrue(result);
            Assert.AreEqual(OrderStatus.Submitted, order.Status);
            Assert.AreEqual(nameof(Order.Status), changedPropertyName);
        }

        [TestMethod]
        public void TrySubmit_CalledTwice_ReturnsFalseAndRemainsSubmitted()
        {
            Order order = CreateOrder(OrderStatus.Pending);
            Assert.IsTrue(order.TrySubmit());

            bool result = order.TrySubmit();

            Assert.IsFalse(result);
            Assert.AreEqual(OrderStatus.Submitted, order.Status);
        }

        [DataTestMethod]
        [DataRow(OrderStatus.Submitted)]
        [DataRow(OrderStatus.PartiallyFilled)]
        [DataRow(OrderStatus.Filled)]
        [DataRow(OrderStatus.Rejected)]
        [DataRow(OrderStatus.Cancelled)]
        public void TrySubmit_NonPendingStatus_ReturnsFalseAndPreservesStatus(OrderStatus status)
        {
            Order order = CreateOrder(status);

            bool result = order.TrySubmit();

            Assert.IsFalse(result);
            Assert.AreEqual(status, order.Status);
        }

        [TestMethod]
        public void TrySubmit_UndefinedStatus_ReturnsFalseAndPreservesUndefinedValue()
        {
            OrderStatus undefinedStatus = (OrderStatus)999;
            Order order = CreateOrder(undefinedStatus);

            bool result = order.TrySubmit();

            Assert.IsFalse(result);
            Assert.AreEqual(undefinedStatus, order.Status);
        }

        [TestMethod]
        public void TrySubmit_Pending_PreservesAllOtherOrderFields()
        {
            DateTime createdAt = new DateTime(2026, 9, 14, 14, 30, 0, DateTimeKind.Local);
            Order order = new Order
            {
                OrderId = 42,
                CreatedAt = createdAt,
                Symbol = "2330",
                Side = OrderSide.Sell,
                Price = 987.5m,
                Quantity = 3000,
                Status = OrderStatus.Pending
            };

            bool result = order.TrySubmit();

            Assert.IsTrue(result);
            Assert.AreEqual(OrderStatus.Submitted, order.Status);
            Assert.AreEqual(42, order.OrderId);
            Assert.AreEqual(createdAt, order.CreatedAt);
            Assert.AreEqual("2330", order.Symbol);
            Assert.AreEqual(OrderSide.Sell, order.Side);
            Assert.AreEqual(987.5m, order.Price);
            Assert.AreEqual(3000L, order.Quantity);
        }

        private static Order CreateOrder(OrderStatus status)
        {
            return new Order
            {
                OrderId = 1,
                CreatedAt = new DateTime(2026, 9, 14),
                Symbol = "0050",
                Side = OrderSide.Buy,
                Price = 100m,
                Quantity = 10,
                Status = status
            };
        }
    }
}
