using System;
using System.Windows.Threading;

namespace TradingPractice.Wpf.ViewModels
{
    /// <summary>
    /// Queue actions in arrival order on the owning UI thread, even when called from
    /// that thread. Never execute inline: report notifications must not re-enter an
    /// environment command that has not returned yet.
    /// </summary>
    public interface IUiDispatcher
    {
        void Post(Action action);
    }

    public sealed class DispatcherUiDispatcher : IUiDispatcher
    {
        private readonly Dispatcher _dispatcher;

        // The composition root supplies its UI Dispatcher, not a callback's thread.
        public DispatcherUiDispatcher(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        }

        public void Post(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            _dispatcher.BeginInvoke(action, DispatcherPriority.Normal);
        }
    }
}
