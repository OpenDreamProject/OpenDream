using System.Threading.Tasks;
using Robust.Shared.Timing;

namespace OpenDreamRuntime.Procs;

// Handles delay processing for sleep() and spawn().

public sealed partial class ProcScheduler {
    [Dependency] private IGameTiming _gameTiming = default!;

    // Ordered by the tick to wake on, then by when the delay started,
    // because PriorityQueue doesn't keep the order of equal priorities.
    private readonly PriorityQueue<DelayTicker, (uint TicksAt, ulong Started)> _tickers = new();
    private readonly PriorityQueue<DelayTicker, (uint TicksAt, ulong Started)> _walkTickers = new();
    private ulong _delaysStarted;

    // This is for deferred tasks that need to fire in the current tick.
    private readonly Queue<TaskCompletionSource> _deferredTasks = new();

    /// <summary>
    /// Create a task that will delay by an amount of time, following the rules for <c>sleep</c> and <c>spawn</c>.
    /// </summary>
    /// <param name="deciseconds">
    /// The amount of time, in deciseconds, to sleep. Gets rounded down to a number of ticks.
    /// </param>
    public Task CreateDelay(float deciseconds) {
        // BYOND stores sleep/spawn delays with an exact amount of ticks.
        // Yes, this means that if you change world.fps/tick_lag while sleeping,
        // those sleep delays can speed up/slow down. We're replicating that here.
        var periodDs = _gameTiming.TickPeriod.TotalSeconds * 10;
        var countTicks = (int)(deciseconds / periodDs);

        // Anything above 0 deciseconds should be at least 1 tick
        countTicks = (deciseconds > 0f) ? Math.Max(countTicks, 1) : countTicks;

        return CreateDelayTicks(countTicks);
    }

    /// <summary>
    /// Create a task that will delay by an amount of game ticks
    /// </summary>
    /// <param name="ticks">
    /// The amount of ticks to sleep.
    /// </param>
    public Task CreateDelayTicks(int ticks) {
        if (ticks <= 0) {
            // When the delay is <= zero, we should run again in the current tick.
            // Now, BYOND apparently does have a difference between 0 and -1, but we're not quite sure what it is yet.
            // This is "good enough" for now.
            // They both delay execution and allow other sleeping procs in the current tick to run immediately.
            // We achieve this by putting the proc on the _deferredTasks lists, so it can be immediately executed again.

            var defTcs = new TaskCompletionSource();
            _deferredTasks.Enqueue(defTcs);
            return defTcs.Task;
        }

        return InsertTask(_tickers, ticks);
    }

    /// <summary>
    /// Create a task that will delay by an amount of game ticks, for <c>walk</c> and the like.
    /// It ends before any <c>sleep</c> or <c>spawn</c> that ends on the same tick.
    /// </summary>
    /// <param name="ticks">
    /// The amount of ticks until the next step. At least 1.
    /// </param>
    public Task CreateWalkDelay(int ticks) {
        return InsertTask(_walkTickers, ticks);
    }

    /// <summary>
    /// Insert a ticker into a queue to maintain sorted order
    /// </summary>
    private Task InsertTask(PriorityQueue<DelayTicker, (uint, ulong)> tickers, int ticks) {
        var tcs = new TaskCompletionSource();
        var ticker = new DelayTicker(tcs) { TicksAt = _gameTiming.CurTick.Value + (uint)ticks }; //safe cast because ticks is always positive here

        tickers.Enqueue(ticker, (ticker.TicksAt, _delaysStarted++));
        return tcs.Task;
    }

    private void UpdateDelays() {
        UpdateDelays(_walkTickers);
        UpdateDelays(_tickers);
    }

    private void UpdateDelays(PriorityQueue<DelayTicker, (uint, ulong)> tickers) {
        while(tickers.Count > 0) {
            var ticker = tickers.Peek();
            if(ticker.TicksAt > _gameTiming.CurTick.Value)
                break; //queue is sorted, so if we hit a ticker that isn't ready, we can stop
            tickers.Dequeue();
            ticker.TaskCompletionSource.TrySetResult();
            ResumeScheduled();
        }
    }

    private sealed class DelayTicker {
        public readonly TaskCompletionSource TaskCompletionSource;
        public required uint TicksAt;

        public DelayTicker(TaskCompletionSource taskCompletionSource) {
            TaskCompletionSource = taskCompletionSource;
        }
    }
}
