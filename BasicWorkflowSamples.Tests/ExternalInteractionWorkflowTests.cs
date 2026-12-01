using Dapr.Workflow;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class ExternalInteractionWorkflowTests
{
    private const string EventName = "approval-event";

    private static WorkflowContext CreateContext()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult("Hello World"));
        return context;
    }

    [Fact]
    public async Task RunAsync_WhenApproved_CallsActivityAndReturnsItsResult()
    {
        var context = CreateContext();
        context.WaitForExternalEventAsync<ApprovalEvent>(EventName, TimeSpan.FromSeconds(20))
            .Returns(Task.FromResult(new ApprovalEvent(true)));

        var result = await new ExternalInteractionWorkflow().RunAsync(context, "World");

        Assert.Equal("Hello World", result);
        await context.Received(1).CallActivityAsync<string>(
            nameof(CreateGreetingActivity),
            "World",
            Arg.Any<WorkflowTaskOptions?>());
        context.DidNotReceive().SetCustomStatus(Arg.Any<object?>());
    }

    [Fact]
    public async Task RunAsync_WhenNotApproved_ReturnsEmptyStringWithoutCallingActivity()
    {
        var context = CreateContext();
        context.WaitForExternalEventAsync<ApprovalEvent>(EventName, TimeSpan.FromSeconds(20))
            .Returns(Task.FromResult(new ApprovalEvent(false)));

        var result = await new ExternalInteractionWorkflow().RunAsync(context, "World");

        Assert.Equal(string.Empty, result);
        await context.DidNotReceive().CallActivityAsync<string>(
            Arg.Any<string>(),
            Arg.Any<object?>(),
            Arg.Any<WorkflowTaskOptions?>());
    }

    [Fact]
    public async Task RunAsync_WhenTheWaitTimesOut_SetsCustomStatusAndReturnsEmptyString()
    {
        var context = CreateContext();
        context.WaitForExternalEventAsync<ApprovalEvent>(EventName, TimeSpan.FromSeconds(20))
            .ThrowsAsync(new TaskCanceledException());

        var result = await new ExternalInteractionWorkflow().RunAsync(context, "World");

        Assert.Equal(string.Empty, result);
        context.Received(1).SetCustomStatus("Wait for external event is cancelled due to timeout.");
        await context.DidNotReceive().CallActivityAsync<string>(
            Arg.Any<string>(),
            Arg.Any<object?>(),
            Arg.Any<WorkflowTaskOptions?>());
    }
}
