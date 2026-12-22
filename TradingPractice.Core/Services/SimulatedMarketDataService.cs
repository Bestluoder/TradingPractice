using System;
using System.Collections.Generic;
using TradingPractice.Core.Models;

namespace TradingPractice.Core.Services
{
    public interface IMarketDataSimulator
    {
        IReadOnlyList<MarketQuote> CreateInitialQuotes();

        void UpdateQuotes(IEnumerable<MarketQuote> quotes);
    }

    public sealed class SimulatedMarketDataService : IMarketDataSimulator
    {
        private const decimal MaximumStepRate = 0.005m;

        private readonly Func<double> _nextRandom;
        private readonly Func<DateTime> _clock;

        public SimulatedMarketDataService()
            : this(CreateRandomProvider(), () => DateTime.Now)
        {
        }

        public SimulatedMarketDataService(
            Func<double> nextRandom,
            Func<DateTime> clock)
        {
            _nextRandom = nextRandom
                ?? throw new ArgumentNullException(nameof(nextRandom));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public IReadOnlyList<MarketQuote> CreateInitialQuotes()
        {
            DateTime initialTime = _clock();

            return new List<MarketQuote>
            {
                new MarketQuote("2330", 1000m, initialTime),
                new MarketQuote("2317", 200m, initialTime),
                new MarketQuote("2454", 1500m, initialTime)
            };
        }

        public void UpdateQuotes(IEnumerable<MarketQuote> quotes)
        {
            if (quotes == null)
            {
                throw new ArgumentNullException(nameof(quotes));
            }

            DateTime requestedUpdateTime = _clock();

            foreach (MarketQuote quote in quotes)
            {
                if (quote == null)
                {
                    throw new ArgumentException(
                        "The quote collection cannot contain null items.",
                        nameof(quotes));
                }

                decimal stepRate = GetNextStepRate();
                decimal lastPrice = quote.LastPrice * (1m + stepRate);
                decimal change = lastPrice - quote.InitialPrice;
                decimal changePercent =
                    change / quote.InitialPrice * 100m;
                DateTime updateTime = requestedUpdateTime > quote.UpdatedAt
                    ? requestedUpdateTime
                    : quote.UpdatedAt.AddTicks(1);

                quote.ApplyUpdate(
                    lastPrice,
                    change,
                    changePercent,
                    updateTime);
            }
        }

        private decimal GetNextStepRate()
        {
            double sample = _nextRandom();

            if (double.IsNaN(sample)
                || double.IsInfinity(sample)
                || sample < 0d
                || sample > 1d)
            {
                throw new InvalidOperationException(
                    "The random source must return a value from zero to one.");
            }

            return ((decimal)sample * 2m - 1m) * MaximumStepRate;
        }

        private static Func<double> CreateRandomProvider()
        {
            var random = new Random();
            return random.NextDouble;
        }
    }
}
