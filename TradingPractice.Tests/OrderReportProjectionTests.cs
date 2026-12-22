using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TradingPractice.Core.Integration;
using TradingPractice.Core.Models;

namespace TradingPractice.Tests
{
    [TestClass]
    public class OrderReportProjectionTests
    {
        private static readonly DateTimeOffset FillTime =
            new DateTimeOffset(2026, 9, 14, 1, 30, 0, TimeSpan.Zero);

        [TestMethod]
        public void Pending_HasInvariantClientIdAndInactiveQuantities()
        {
            var order = CreateOrder();
            Assert.AreEqual("TP-1", order.ClientOrderId);
            Assert.IsTrue(string.IsNullOrEmpty(order.CoreOrderId));
            Assert.AreEqual(OrderStatus.Pending, order.Status);
            Assert.AreEqual(10L, order.Quantity);
            Assert.AreEqual(0L, order.FilledQuantity);
            Assert.AreEqual(0L, order.CancelledQuantity);
            Assert.AreEqual(10L, order.UnfilledQuantity);
            Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            Assert.AreEqual(0L, order.LastAppliedEventSequence);
            Assert.IsNull(order.LastFillPrice);
            Assert.IsNull(order.LastFillTimeUtc);

            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            try
            {
                var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
                culture.NumberFormat.NegativeSign = "custom";
                CultureInfo.CurrentCulture = culture;
                order.OrderId = -1;
                Assert.AreEqual("TP--1", order.ClientOrderId);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestMethod]
        public void TryApplyReport_AcceptedFillCancelled_PreservesFillAndPublishesCompleteSnapshots()
        {
            var order = CreateOrder();
            var changed = new List<string>();
            Action assertSnapshot = null;
            order.PropertyChanged += (sender, args) =>
            {
                changed.Add(args.PropertyName);
                assertSnapshot();
            };

            assertSnapshot = () =>
            {
                Assert.AreEqual(OrderStatus.Submitted, order.Status);
                Assert.AreEqual("CORE-1", order.CoreOrderId);
                Assert.AreEqual(0L, order.FilledQuantity);
                Assert.AreEqual(0L, order.CancelledQuantity);
                Assert.AreEqual(10L, order.UnfilledQuantity);
                Assert.AreEqual(10L, order.ActiveRemainingQuantity);
                Assert.AreEqual(1L, order.LastAppliedEventSequence);
            };
            Assert.IsTrue(order.TryApplyReport(Accepted()));
            assertSnapshot();
            CollectionAssert.Contains(changed, nameof(Order.CoreOrderId));
            CollectionAssert.Contains(changed, nameof(Order.Status));
            CollectionAssert.Contains(changed, nameof(Order.ActiveRemainingQuantity));
            CollectionAssert.Contains(changed, nameof(Order.LastAppliedEventSequence));

            changed.Clear();
            assertSnapshot = () => AssertPartial(order);
            Assert.IsTrue(order.TryApplyReport(Fill()));
            assertSnapshot();
            foreach (string name in new[] { nameof(Order.Status), nameof(Order.FilledQuantity),
                nameof(Order.UnfilledQuantity), nameof(Order.ActiveRemainingQuantity),
                nameof(Order.LastFillPrice), nameof(Order.LastFillTimeUtc),
                nameof(Order.LastAppliedEventSequence) })
            {
                CollectionAssert.Contains(changed, name);
            }

            changed.Clear();
            assertSnapshot = () => AssertCancelled(order);
            Assert.IsTrue(order.TryApplyReport(Cancelled()));
            assertSnapshot();
            CollectionAssert.Contains(changed, nameof(Order.Status));
            CollectionAssert.Contains(changed, nameof(Order.CancelledQuantity));
            CollectionAssert.Contains(changed, nameof(Order.ActiveRemainingQuantity));
            CollectionAssert.Contains(changed, nameof(Order.LastAppliedEventSequence));
            CollectionAssert.DoesNotContain(changed, nameof(Order.LastFillPrice));
            CollectionAssert.DoesNotContain(changed, nameof(Order.LastFillTimeUtc));
        }

        [TestMethod]
        public void TryApplyReport_DuplicateOrOlderEvent_DoesNotChangeOrNotify()
        {
            var order = CreateOrder();
            Assert.IsTrue(order.TryApplyReport(Accepted()));
            Assert.IsTrue(order.TryApplyReport(Fill()));
            Assert.IsTrue(order.TryApplyReport(Cancelled()));
            int notifications = 0;
            order.PropertyChanged += (sender, args) => notifications++;

            Assert.IsFalse(order.TryApplyReport(Cancelled()));
            Assert.IsFalse(order.TryApplyReport(Fill()));
            Assert.IsFalse(order.TryApplyReport(Accepted()));
            AssertCancelled(order);
            Assert.AreEqual(0, notifications);
        }

        [TestMethod]
        public void TryApplyReport_MismatchedIdentityOrQuantity_LeavesEntireSnapshotUnchanged()
        {
            var order = CreateOrder();
            Assert.IsTrue(order.TryApplyReport(Accepted()));
            Assert.IsTrue(order.TryApplyReport(Fill()));
            int notifications = 0;
            order.PropertyChanged += (sender, args) => notifications++;
            foreach (OrderReport report in new[]
            {
                Cancelled("tp-1"), Cancelled("TP-2"),
                Cancelled(coreId: "core-1"), Cancelled(coreId: "CORE-2"),
                Cancelled(originalQuantity: 11), null
            })
            {
                Assert.IsFalse(order.TryApplyReport(report));
                AssertPartial(order);
                Assert.AreEqual("TP-1", order.ClientOrderId);
                Assert.AreEqual("AAPL", order.Symbol);
                Assert.AreEqual(OrderSide.Buy, order.Side);
                Assert.AreEqual(100m, order.Price);
            }
            Assert.AreEqual(0, notifications);
        }

        [TestMethod]
        public void TryApplyReport_BeforeAccepted_RejectsFillAndMismatchedAcceptance()
        {
            var order = CreateOrder();
            int notifications = 0;
            order.PropertyChanged += (sender, args) => notifications++;
            Assert.IsFalse(order.TryApplyReport(Fill()));
            Assert.IsFalse(order.TryApplyReport(Accepted("tp-1")));
            Assert.IsFalse(order.TryApplyReport(Accepted(originalQuantity: 11)));
            Assert.AreEqual(OrderStatus.Pending, order.Status);
            Assert.IsTrue(string.IsNullOrEmpty(order.CoreOrderId));
            Assert.AreEqual(0L, order.LastAppliedEventSequence);
            Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            Assert.AreEqual(10L, order.UnfilledQuantity);
            Assert.AreEqual(0, notifications);
        }

        [TestMethod]
        public void TryCancel_LocalPending_CancelsAllWithoutCoreAcceptance()
        {
            var order = CreateOrder();
            var changed = new List<string>();
            order.PropertyChanged += (sender, args) =>
            {
                changed.Add(args.PropertyName);
                Assert.AreEqual(OrderStatus.Cancelled, order.Status);
                Assert.AreEqual(10L, order.CancelledQuantity);
                Assert.AreEqual(10L, order.UnfilledQuantity);
                Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            };
            Assert.IsTrue(order.TryCancel());
            Assert.AreEqual(10L, order.Quantity);
            Assert.AreEqual(0L, order.FilledQuantity);
            Assert.AreEqual(10L, order.CancelledQuantity);
            Assert.AreEqual(10L, order.UnfilledQuantity);
            Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            Assert.AreEqual(0L, order.LastAppliedEventSequence);
            Assert.IsTrue(string.IsNullOrEmpty(order.CoreOrderId));
            CollectionAssert.Contains(changed, nameof(Order.CancelledQuantity));
            CollectionAssert.Contains(changed, nameof(Order.Status));
            changed.Clear();
            Assert.IsFalse(order.TryCancel());
            Assert.AreEqual(0, changed.Count);
        }

        [TestMethod]
        public void Quantity_SupportsLongAndNotifiesDependentPendingValues()
        {
            var order = CreateOrder();
            var changed = new List<string>();
            order.PropertyChanged += (sender, args) => changed.Add(args.PropertyName);
            order.Quantity = 3000000000L;
            order.OrderId = 2;
            Assert.AreEqual(3000000000L, order.Quantity);
            Assert.AreEqual(3000000000L, order.UnfilledQuantity);
            Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            Assert.AreEqual("TP-2", order.ClientOrderId);
            CollectionAssert.Contains(changed, nameof(Order.Quantity));
            CollectionAssert.Contains(changed, nameof(Order.UnfilledQuantity));
            CollectionAssert.Contains(changed, nameof(Order.ClientOrderId));
        }

        private static Order CreateOrder()
        {
            return new Order { OrderId = 1, Symbol = "AAPL", Side = OrderSide.Buy,
                Price = 100m, Quantity = 10, Status = OrderStatus.Pending };
        }

        private static OrderReport Accepted(string clientId = "TP-1", long originalQuantity = 10)
        {
            return new OrderReport(clientId, "CORE-1", OrderReportKind.Accepted,
                OrderStatus.Submitted, originalQuantity, 0, 0, 0, null, null, 1);
        }

        private static OrderReport Fill()
        {
            return new OrderReport("TP-1", "CORE-1", OrderReportKind.Fill,
                OrderStatus.PartiallyFilled, 10, 4, 4, 0, 100m, FillTime, 2);
        }

        private static OrderReport Cancelled(string clientId = "TP-1",
            string coreId = "CORE-1", long originalQuantity = 10)
        {
            return new OrderReport(clientId, coreId, OrderReportKind.Cancelled,
                OrderStatus.Cancelled, originalQuantity, 0, 4, originalQuantity == 11 ? 7 : 6,
                null, FillTime.AddSeconds(1), 3);
        }

        private static void AssertPartial(Order order)
        {
            Assert.AreEqual("CORE-1", order.CoreOrderId);
            Assert.AreEqual(OrderStatus.PartiallyFilled, order.Status);
            Assert.AreEqual(10L, order.Quantity);
            Assert.AreEqual(4L, order.FilledQuantity);
            Assert.AreEqual(0L, order.CancelledQuantity);
            Assert.AreEqual(6L, order.UnfilledQuantity);
            Assert.AreEqual(6L, order.ActiveRemainingQuantity);
            Assert.AreEqual((decimal?)100m, order.LastFillPrice);
            Assert.AreEqual((DateTimeOffset?)FillTime, order.LastFillTimeUtc);
            Assert.AreEqual(2L, order.LastAppliedEventSequence);
        }

        private static void AssertCancelled(Order order)
        {
            Assert.AreEqual("CORE-1", order.CoreOrderId);
            Assert.AreEqual(OrderStatus.Cancelled, order.Status);
            Assert.AreEqual(10L, order.Quantity);
            Assert.AreEqual(4L, order.FilledQuantity);
            Assert.AreEqual(6L, order.CancelledQuantity);
            Assert.AreEqual(6L, order.UnfilledQuantity);
            Assert.AreEqual(0L, order.ActiveRemainingQuantity);
            Assert.AreEqual((decimal?)100m, order.LastFillPrice);
            Assert.AreEqual((DateTimeOffset?)FillTime, order.LastFillTimeUtc);
            Assert.AreEqual(3L, order.LastAppliedEventSequence);
        }
    }
}
