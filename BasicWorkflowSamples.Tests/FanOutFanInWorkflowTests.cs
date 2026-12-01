using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class FanOutFanInWorkflowTests
{
    [Fact]
    public async Task RunAsync_SchedulesOneActivityPerNameAndReturnsTheGreetingsInInputOrder()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => Task.FromResult($"Hi {call.ArgAt<object?>(1)}"));

        var result = await new FanOutFanInWorkflow().RunAsync(
            context,
            ["Amsterdam", "Chicago", "New York"]);

        Assert.Equal(["Hi Amsterdam", "Hi Chicago", "Hi New York"], result);
        foreach (var name in new[] { "Amsterdam", "Chicago", "New York" })
        {
            await context.Received(1).CallActivityAsync<string>(
                nameof(CreateGreetingActivity),
                name,
                Arg.Any<WorkflowTaskOptions?>());
        }
    }

    [Fact]
    public async Task RunAsync_WithNoNames_ReturnsAnEmptyArrayWithoutCallingActivities()
    {
        var context = Substitute.For<WorkflowContext>();

        var result = await new FanOutFanInWorkflow().RunAsync(context, []);

        Assert.Empty(result);
        Assert.DoesNotContain(
            context.ReceivedCalls(),
            c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync));
    }
}
