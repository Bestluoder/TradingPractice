using System;

namespace TradingPractice.Core.Integration
{
    /// <summary>Replay progress only; order updates have a single source, OrderReported.</summary>
    public sealed class ReplayAdvanceResult
    {
        public ReplayAdvanceResult(DateTimeOffset? virtualTimeUtc, int processedTickCount,
            bool isCompleted, long lastEventSequence)
        {
            if (processedTickCount < 0)
                throw new ArgumentOutOfRangeException(nameof(processedTickCount));
            if (lastEventSequence < 0)
                throw new ArgumentOutOfRangeException(nameof(lastEventSequence));
            VirtualTimeUtc = virtualTimeUtc?.ToUniversalTime();
            ProcessedTickCount = processedTickCount;
            IsCompleted = isCompleted;
            LastEventSequence = lastEventSequence;
        }

        public DateTimeOffset? VirtualTimeUtc { get; }
        /// <summary>Number of market ticks processed by this Advance call.</summary>
        public int ProcessedTickCount { get; }
        public bool IsCompleted { get; }
        /// <summary>Last sequence in the session, including earlier calls; 0 before any report.</summary>
        public long LastEventSequence { get; }
    }
}
