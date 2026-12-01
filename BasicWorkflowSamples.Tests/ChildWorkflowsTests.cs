using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class ChildWorkflowsTests
{
    [Fact]
    public async Task RunAsync_CallsTheFourChildWorkflowsInOrderAndReturnsTheFanOutFanInResult()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallChildWorkflowAsync<string>(
                Arg.Is(nameof(HelloWorldWorkflow)), Arg.Any<object?>(), Arg.Any<ChildWorkflowTaskOptions?>())
            .Returns(Task.FromResult("hello"));
        context.CallChildWorkflowAsync<string>(
                Arg.Is(nameof(ChainingWorkflow)), Arg.Any<object?>(), Arg.Any<ChildWorkflowTaskOptions?>())
            .Returns(Task.FromResult("chain"));
        context.CallChildWorkflowAsync<string>(
                Arg.Is(nameof(MonitorWorkflow)), Arg.Any<object?>(), Arg.Any<ChildWorkflowTaskOptions?>())
            .Returns(Task.FromResult("monitor"));
        context.CallChildWorkflowAsync<string[]>(
                Arg.Is(nameof(FanOutFanInWorkflow)), Arg.Any<object?>(), Arg.Any<ChildWorkflowTaskOptions?>())
            .Returns(Task.FromResult(new[] { "a", "b", "c" }));

        var result = await new ChildWorkflows().RunAsync(context, "World");

        Assert.Equal(["a", "b", "c"], result);

        var calls = context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallChildWorkflowAsync))
            .Select(c => (Name: (string)c.GetArguments()[0]!, Input: c.GetArguments()[1]))
            .ToList();
        Assert.Equal(
            [nameof(HelloWorldWorkflow), nameof(ChainingWorkflow), nameof(MonitorWorkflow), nameof(FanOutFanInWorkflow)],
            calls.Select(c => c.Name));
        Assert.Equal("World", calls[0].Input);
        Assert.Equal("hello", calls[1].Input);
        Assert.Equal(0, calls[2].Input);
        Assert.Equal(new[] { "hello", "chain", "monitor" }, Assert.IsType<string[]>(calls[3].Input));
    }
}
