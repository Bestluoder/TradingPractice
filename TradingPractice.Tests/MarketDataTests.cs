using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using TradingPractice.Core.Models;
using TradingPractice.Core.Services;

namespace TradingPractice.Tests
{
    [TestClass]
    public class MarketDataTests
    {
        [TestMethod]
        public void CreateInitialQuotes_ReturnsThreeFixedSymbolsWithPositivePrices()
        {
            DateTime initialTime = new DateTime(2026, 9, 14, 9, 0, 0);
            var service = new SimulatedMarketDataService(
                () => 0.5d,
                () => initialTime);

            IReadOnlyList<MarketQuote> quotes = service.CreateInitialQuotes();

            CollectionAssert.AreEqual(
                new[] { "2330", "2317", "2454" },
                quotes.Select(quote => quote.Symbol).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1000m, 200m, 1500m },
                quotes.Select(quote => quote.LastPrice).ToArray());
            Assert.IsTrue(quotes.All(quote => quote.LastPrice > 0m));
            Assert.IsTrue(quotes.All(quote => quote.Change == 0m));
            Assert.IsTrue(quotes.All(quote => quote.ChangePercent == 0m));
            Assert.IsTrue(quotes.All(quote => quote.UpdatedAt == initialTime));
        }

        [TestMethod]
        public void UpdateQuotes_UpdatesExistingObjectsWithinLimitAndCalculatesDerivedValues()
        {
            DateTime currentTime = new DateTime(2026, 9, 14, 9, 0, 0);
            var service = new SimulatedMarketDataService(
                () => 0.75d,
                () => currentTime);
            IReadOnlyList<MarketQuote> quotes = service.CreateInitialQuotes();
            MarketQuote[] originalQuotes = quotes.ToArray();
            decimal[] previousPrices = quotes
                .Select(quote => quote.LastPrice)
                .ToArray();
            var changedProperties = new List<string>();
            quotes[0].PropertyChanged +=
                (sender, args) => changedProperties.Add(args.PropertyName);
            currentTime = currentTime.AddSeconds(1);

            service.UpdateQuotes(quotes);

            for (int index = 0; index < quotes.Count; index++)
            {
                Assert.AreSame(originalQuotes[index], quotes[index]);
                Assert.IsTrue(quotes[index].LastPrice > 0m);
                Assert.IsTrue(
                    Math.Abs(quotes[index].LastPrice - previousPrices[index])
                    <= previousPrices[index] * 0.005m);
                Assert.AreEqual(
                    quotes[index].LastPrice - previousPrices[index],
                    quotes[index].Change);
                Assert.AreEqual(
                    quotes[index].Change / previousPrices[index] * 100m,
                    quotes[index].ChangePercent);
                Assert.AreEqual(currentTime, quotes[index].UpdatedAt);
            }

            CollectionAssert.AreEquivalent(
                new[]
                {
                    nameof(MarketQuote.LastPrice),
                    nameof(MarketQuote.Change),
                    nameof(MarketQuote.ChangePercent),
                    nameof(MarketQuote.UpdatedAt)
                },
                changedProperties);

            decimal[] firstStepPrices = quotes
                .Select(quote => quote.LastPrice)
                .ToArray();
            currentTime = currentTime.AddSeconds(1);

            service.UpdateQuotes(quotes);

            for (int index = 0; index < quotes.Count; index++)
            {
                Assert.AreSame(originalQuotes[index], quotes[index]);
                Assert.IsTrue(
                    Math.Abs(quotes[index].LastPrice - firstStepPrices[index])
                    <= firstStepPrices[index] * 0.005m);
                Assert.AreEqual(
                    quotes[index].LastPrice - previousPrices[index],
                    quotes[index].Change);
                Assert.AreEqual(
                    quotes[index].Change / previousPrices[index] * 100m,
                    quotes[index].ChangePercent);
                Assert.AreEqual(currentTime, quotes[index].UpdatedAt);
            }
        }

        [TestMethod]
        public void UpdateQuotes_WithMaximumNegativeStep_KeepsPricePositive()
        {
            DateTime currentTime = new DateTime(2026, 9, 14, 9, 0, 0);
            var service = new SimulatedMarketDataService(
                () => 0d,
                () => currentTime);
            var quote = new MarketQuote("TEST", 0.01m, currentTime);
            currentTime = currentTime.AddSeconds(1);

            service.UpdateQuotes(new[] { quote });

            Assert.IsTrue(quote.LastPrice > 0m);
            Assert.AreEqual(0.00995m, quote.LastPrice);
            Assert.AreEqual(currentTime, quote.UpdatedAt);
        }
    }
}
