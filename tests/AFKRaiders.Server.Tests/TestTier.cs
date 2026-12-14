namespace AFKRaiders.Server.Tests;

/// <summary>
/// Suite tiers (docs/COPILOT_WORKFLOW.md). Fast runs <c>--filter "Category!=Full"</c>; Full runs every
/// test plus the S6-1 parity report. Mark only long measurement, parity or frozen-hash matrices as Full.
/// </summary>
internal static class TestTier
{
    public const string Category = "Category";
    public const string Full = "Full";
}

/// <summary>
/// Runs independent, individually seeded simulations on one process-wide pool of dedicated background
/// threads, so concurrent batches from different test classes share the CPU instead of oversubscribing it
/// and never starve the thread pool used by hosted-service and web-host tests. Queued runs start
/// longest-first by their estimated cost (ties in submission order) to shorten the critical path. Each run
/// must construct its own simulation or coordinator and must not call <see cref="ParallelRuns"/> itself;
/// results keep input order so aggregates and reports
/// are unchanged. When runs fail, the task faults with every failure in input order, so awaiting it or
/// blocking on it rethrows the lowest-index failure unwrapped.
/// </summary>
internal static class ParallelRuns
{
    private const string WorkersVariable = "AFK_TEST_WORKERS";
    private static readonly object Gate = new();
    private static readonly PriorityQueue<Action, (double NegativeCost, long Sequence)> Queue = new();
    private static long sequence;
    private static int startedWorkers;
    [ThreadStatic] private static bool isWorker;

    private static int WorkerCount =>
        int.TryParse(Environment.GetEnvironmentVariable(WorkersVariable), out var workers) && workers > 0
            ? workers
            : Environment.ProcessorCount;

    public static TResult[] Map<TInput, TResult>(
        IEnumerable<TInput> inputs, Func<TInput, TResult> run, Func<TInput, double>? estimatedCost = null) =>
        Start(inputs, run, estimatedCost).GetAwaiter().GetResult();

    /// <param name="estimatedCost">Relative cost used only for scheduling order; it never affects results.</param>
    public static Task<TResult[]> Start<TInput, TResult>(
        IEnumerable<TInput> inputs, Func<TInput, TResult> run, Func<TInput, double>? estimatedCost = null)
    {
        var items = inputs.ToArray();
        if (isWorker)
            throw new InvalidOperationException(
                "A ParallelRuns run must not start nested runs; it would wait on the pool it occupies.");

        var results = new TResult[items.Length];
        if (items.Length == 0)
            return Task.FromResult(results);

        var failures = new Exception?[items.Length];
        var completion = new TaskCompletionSource<TResult[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var remaining = items.Length;
        lock (Gate)
        {
            for (var index = 0; index < items.Length; index++)
            {
                var itemIndex = index;
                Queue.Enqueue(() =>
                {
                    try
                    {
                        results[itemIndex] = run(items[itemIndex]);
                    }
                    catch (Exception exception)
                    {
                        failures[itemIndex] = exception;
                    }

                    if (Interlocked.Decrement(ref remaining) != 0)
                        return;
                    var allFailures = failures.OfType<Exception>().ToArray();
                    if (allFailures.Length == 0)
                        completion.SetResult(results);
                    else
                        completion.SetException(allFailures);
                }, (-(estimatedCost?.Invoke(items[itemIndex]) ?? 1), sequence++));
            }

            while (startedWorkers < WorkerCount)
            {
                startedWorkers++;
                new Thread(Work) { IsBackground = true, Name = "ParallelRuns" }.Start();
            }

            Monitor.PulseAll(Gate);
        }

        return completion.Task;
    }

    private static void Work()
    {
        isWorker = true;
        while (true)
        {
            Action next;
            lock (Gate)
            {
                while (!Queue.TryDequeue(out next!, out _))
                    Monitor.Wait(Gate);
            }

            next();
        }
    }
}
