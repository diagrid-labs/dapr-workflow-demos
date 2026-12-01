using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class MonitorWorkflowTests
{
    [Fact]
    public async Task RunAsync_BelowTen_WaitsOneSecondAndContinuesAsNewWithIncrementedCounter()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult("Hey 3"));

        var result = await new MonitorWorkflow().RunAsync(context, 3);

        Assert.Equal("Hey 3", result);
        await context.Received(1).CallActivityAsync<string>(
            nameof(CreateGreetingActivity),
            "3",
            Arg.Any<WorkflowTaskOptions?>());
        await context.Received(1).CreateTimer(TimeSpan.FromSeconds(1), Arg.Any<CancellationToken>());
        context.Received(1).ContinueAsNew(4, Arg.Any<bool>());
    }

    [Fact]
    public async Task RunAsync_AtTen_StopsWithoutTimerOrContinueAsNew()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult("Hey 10"));

        var result = await new MonitorWorkflow().RunAsync(context, 10);

        Assert.Equal("Hey 10", result);
        await context.Received(1).CallActivityAsync<string>(
            nameof(CreateGreetingActivity),
            "10",
            Arg.Any<WorkflowTaskOptions?>());
        await context.DidNotReceive().CreateTimer(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>());
        context.DidNotReceive().ContinueAsNew(Arg.Any<object?>(), Arg.Any<bool>());
    }
}
