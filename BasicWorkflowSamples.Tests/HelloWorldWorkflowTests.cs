using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class HelloWorldWorkflowTests
{
    [Fact]
    public async Task RunAsync_CallsCreateGreetingActivityOnceWithTheInputAndReturnsItsResult()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(Task.FromResult("Ciao World"));

        var result = await new HelloWorldWorkflow().RunAsync(context, "World");

        Assert.Equal("Ciao World", result);
        await context.Received(1).CallActivityAsync<string>(
            nameof(CreateGreetingActivity),
            "World",
            Arg.Any<WorkflowTaskOptions?>());
    }
}
