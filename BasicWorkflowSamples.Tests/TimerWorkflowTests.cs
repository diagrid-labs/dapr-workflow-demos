using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class TimerWorkflowTests
{
    private static readonly DateTime Now = new(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static WorkflowContext CreateContext()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CurrentUtcDateTime.Returns(Now);
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => Task.FromResult($"Hi {call.ArgAt<object?>(1)}"));
        return context;
    }

    [Fact]
    public async Task RunAsync_WithFutureDate_CreatesTimerUntilThatDateThenCallsActivity()
    {
        var context = CreateContext();
        var when = Now.AddHours(1);

        var result = await new TimerWorkflow().RunAsync(context, new TimerWorkflowInput(when, "World"));

        Assert.Equal("Hi World at 2030-01-01 13:00:00", result);
        await context.Received(1).CreateTimer(when, Arg.Any<CancellationToken>());
        context.Received(1).SetCustomStatus("Waiting for timer: 2030-01-01 13:00:00");
        context.Received(1).SetCustomStatus(null);
        await context.Received(1).CallActivityAsync<string>(
            nameof(CreateGreetingActivity),
            "World at 2030-01-01 13:00:00",
            Arg.Any<WorkflowTaskOptions?>());
    }

    [Fact]
    public async Task RunAsync_WithPastDate_SkipsTheTimerAndCallsActivity()
    {
        var context = CreateContext();
        var when = Now.AddHours(-1);

        var result = await new TimerWorkflow().RunAsync(context, new TimerWorkflowInput(when, "World"));

        Assert.Equal("Hi World at 2030-01-01 11:00:00", result);
        await context.DidNotReceive().CreateTimer(Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        context.DidNotReceive().SetCustomStatus(Arg.Is<object?>(s => s != null));
        await context.Received(1).CallActivityAsync<string>(
            nameof(CreateGreetingActivity),
            "World at 2030-01-01 11:00:00",
            Arg.Any<WorkflowTaskOptions?>());
    }
}
