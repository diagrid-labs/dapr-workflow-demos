using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class ChainingWorkflowTests
{
    [Fact]
    public async Task RunAsync_ChainsThreeActivityCallsAndPassesEachOutputToTheNext()
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(
                Arg.Is(nameof(CreateGreetingActivity)),
                Arg.Any<object?>(),
                Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => Task.FromResult($"Hi {call.ArgAt<object?>(1)}"));

        var result = await new ChainingWorkflow().RunAsync(context, "World");

        Assert.Equal("Hi Hi Hi World", result);

        var inputs = context.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(WorkflowContext.CallActivityAsync))
            .Select(c => (Name: (string)c.GetArguments()[0]!, Input: c.GetArguments()[1]))
            .ToList();
        Assert.Equal(
            new[]
            {
                (nameof(CreateGreetingActivity), (object?)"World"),
                (nameof(CreateGreetingActivity), (object?)"Hi World"),
                (nameof(CreateGreetingActivity), (object?)"Hi Hi World"),
            },
            inputs);
    }
}
