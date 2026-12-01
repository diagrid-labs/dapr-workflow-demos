using Dapr.Workflow;
using NSubstitute;
using Xunit;

namespace BasicWorkflowSamples.Tests;

public class CreateGreetingActivityTests
{
    private static readonly string[] Greetings =
        ["Hello", "Hi", "Hey", "Hola", "Bonjour", "Ciao", "Guten Tag", "Konnichiwa"];

    [Fact]
    public async Task RunAsync_PrefixesTheNameWithOneOfTheKnownGreetings()
    {
        var context = Substitute.For<WorkflowActivityContext>();

        // The greeting is random, so run enough times to exercise several of them.
        for (var i = 0; i < 50; i++)
        {
            var result = await new CreateGreetingActivity().RunAsync(context, "World");

            Assert.EndsWith(" World", result);
            var greeting = result[..^" World".Length];
            Assert.Contains(greeting, Greetings);
        }
    }
}
