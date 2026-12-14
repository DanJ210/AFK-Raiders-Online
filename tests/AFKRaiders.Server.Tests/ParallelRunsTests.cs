namespace AFKRaiders.Server.Tests;

public sealed class ParallelRunsTests
{
    [Fact]
    public async Task ResultsKeepInputOrderRegardlessOfCostOrder()
    {
        var inputs = Enumerable.Range(0, 40).ToArray();

        var results = await ParallelRuns.Start(inputs, value => value * 2, value => value % 7);

        Assert.Equal(inputs.Select(value => value * 2), results);
    }

    [Fact]
    public async Task NestedStartFromARunIsRejected()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ParallelRuns.Start(new[] { 1 }, _ => ParallelRuns.Map(new[] { 2 }, value => value)));

        Assert.Contains("nested", error.Message);
    }

    [Fact]
    public async Task FailuresAreReportedInInputOrder()
    {
        var task = ParallelRuns.Start(Enumerable.Range(0, 6), value =>
            value is 2 or 4 ? throw new InvalidOperationException($"run {value}") : value);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => task);

        Assert.Equal("run 2", error.Message);
        Assert.Equal(["run 2", "run 4"], task.Exception!.InnerExceptions.Select(inner => inner.Message));
    }
}
