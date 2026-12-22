using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TradingPractice.Core.Models
{
    public sealed class MarketQuote : INotifyPropertyChanged
    {
        private decimal _lastPrice;
        private decimal _change;
        private decimal _changePercent;
        private DateTime _updatedAt;

        public MarketQuote(string symbol, decimal initialPrice, DateTime updatedAt)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                throw new ArgumentException("A symbol is required.", nameof(symbol));
            }

            if (initialPrice <= 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialPrice),
                    "The initial price must be greater than zero.");
            }

            Symbol = symbol;
            InitialPrice = initialPrice;
            _lastPrice = initialPrice;
            _updatedAt = updatedAt;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public string Symbol { get; }

        public decimal LastPrice
        {
            get { return _lastPrice; }
        }

        public decimal Change
        {
            get { return _change; }
        }

        public decimal ChangePercent
        {
            get { return _changePercent; }
        }

        public DateTime UpdatedAt
        {
            get { return _updatedAt; }
        }

        internal decimal InitialPrice { get; }

        internal void ApplyUpdate(
            decimal lastPrice,
            decimal change,
            decimal changePercent,
            DateTime updatedAt)
        {
            SetProperty(ref _lastPrice, lastPrice, nameof(LastPrice));
            SetProperty(ref _change, change, nameof(Change));
            SetProperty(
                ref _changePercent,
                changePercent,
                nameof(ChangePercent));
            SetProperty(ref _updatedAt, updatedAt, nameof(UpdatedAt));
        }

        private void SetProperty<T>(
            ref T field,
            T value,
            [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
