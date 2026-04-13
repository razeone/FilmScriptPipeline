using FilmScriptPipeline.Application;
using FilmScriptPipeline.Domain;
using NSubstitute;
using Xunit;

namespace FilmScriptPipeline.Tests;

public class SingleAgentRunnerTests
{
    [Fact]
    public async Task RunsNamedAgentWithCorrectInput()
    {
        var agentDef = new AgentDefinition("analyst", "Analyst", ModelTier.SLM, 1, "Analyze this");

        var registry = Substitute.For<IAgentRegistry>();
        registry.GetAgent("analyst").Returns(agentDef);

        var factory = Substitute.For<IChatClientFactory>();
        factory.CreateClient(ModelTier.SLM).Returns(new TestChatClient("analysis result"));

        var runner = new SingleAgentRunner(registry, factory);
        var result = await runner.RunAsync("analyst", "some screenplay text");

        Assert.Equal("analysis result", result);
        registry.Received(1).GetAgent("analyst");
        factory.Received(1).CreateClient(ModelTier.SLM);
    }

    [Fact]
    public async Task ThrowsWhenAgentNotFound()
    {
        var registry = Substitute.For<IAgentRegistry>();
        registry.GetAgent("unknown").Returns(_ => throw new KeyNotFoundException("Agent not found: 'unknown'"));

        var factory = Substitute.For<IChatClientFactory>();
        var runner = new SingleAgentRunner(registry, factory);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            runner.RunAsync("unknown", "input"));
    }
}
