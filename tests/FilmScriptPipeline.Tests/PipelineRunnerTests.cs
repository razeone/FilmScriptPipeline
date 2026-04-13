using FilmScriptPipeline.Application;
using FilmScriptPipeline.Domain;
using NSubstitute;
using Xunit;

namespace FilmScriptPipeline.Tests;

public class PipelineRunnerTests
{
    private static IPipelineStore CreateMockStore()
    {
        var store = Substitute.For<IPipelineStore>();
        store.StartRunAsync(Arg.Any<ScriptRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => new PipelineRunMetadata(
                Guid.NewGuid(), DateTimeOffset.UtcNow,
                callInfo.Arg<ScriptRequest>().Input[..Math.Min(200, callInfo.Arg<ScriptRequest>().Input.Length)],
                RunStatus.Running, 0));
        store.SavePhaseAsync(Arg.Any<Guid>(), Arg.Any<PipelinePhaseRecord>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        store.CompleteRunAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        return store;
    }

    [Fact]
    public async Task RunsAllAgentsInOrder()
    {
        var registry = Substitute.For<IAgentRegistry>();
        registry.GetOrderedPipeline().Returns(
        [
            new AgentDefinition("agent-1", "First", ModelTier.SLM, 1, "System prompt 1"),
            new AgentDefinition("agent-2", "Second", ModelTier.LLM, 2, "System prompt 2"),
        ]);

        var callOrder = new List<string>();
        var factory = Substitute.For<IChatClientFactory>();
        factory.CreateClient(Arg.Any<ModelTier>()).Returns(callInfo =>
        {
            var tier = callInfo.Arg<ModelTier>();
            return new TestChatClient(messages =>
            {
                var userMsg = messages.Last(m => m.Role == Microsoft.Extensions.AI.ChatRole.User);
                callOrder.Add(tier.ToString());
                return $"[{tier}] processed: {userMsg.Text}";
            });
        });

        var store = CreateMockStore();
        var runner = new PipelineRunner(registry, factory, store);
        var result = await runner.RunAsync(new ScriptRequest("Hello"));

        Assert.True(result.Success);
        Assert.Equal(2, result.Steps.Count);
        Assert.Equal("agent-1", result.Steps[0].AgentName);
        Assert.Equal("agent-2", result.Steps[1].AgentName);
        Assert.Contains("[SLM] processed:", result.Steps[0].Output);
        Assert.Contains("[LLM] processed:", result.Steps[1].Output);
    }

    [Fact]
    public async Task ChainsOutputToNextAgentInput()
    {
        var registry = Substitute.For<IAgentRegistry>();
        registry.GetOrderedPipeline().Returns(
        [
            new AgentDefinition("a", "A", ModelTier.SLM, 1, "prompt"),
            new AgentDefinition("b", "B", ModelTier.LLM, 2, "prompt"),
        ]);

        var inputs = new List<string>();
        var factory = Substitute.For<IChatClientFactory>();
        factory.CreateClient(Arg.Any<ModelTier>()).Returns(_ =>
            new TestChatClient(messages =>
            {
                var userMsg = messages.Last(m => m.Role == Microsoft.Extensions.AI.ChatRole.User);
                inputs.Add(userMsg.Text!);
                return $"output-of-{inputs.Count}";
            }));

        var store = CreateMockStore();
        var runner = new PipelineRunner(registry, factory, store);
        var result = await runner.RunAsync(new ScriptRequest("initial"));

        // First agent receives the original input prefixed with "Solicitud original:"
        Assert.Contains("initial", inputs[0]);
        // Second agent receives a follow-up prompt with accumulated context
        Assert.Contains("Bas\u00e1ndote en todo el contexto anterior", inputs[1]);
        Assert.Equal("output-of-2", result.FinalOutput);
    }

    [Fact]
    public async Task EmptyPipelineReturnsOriginalInput()
    {
        var registry = Substitute.For<IAgentRegistry>();
        registry.GetOrderedPipeline().Returns(new List<AgentDefinition>());

        var factory = Substitute.For<IChatClientFactory>();
        var store = CreateMockStore();
        var runner = new PipelineRunner(registry, factory, store);
        var result = await runner.RunAsync(new ScriptRequest("passthrough"));

        Assert.True(result.Success);
        Assert.Empty(result.Steps);
        Assert.Equal("passthrough", result.FinalOutput);
    }

    [Fact]
    public async Task PersistsRunAndPhasesToStore()
    {
        var registry = Substitute.For<IAgentRegistry>();
        registry.GetOrderedPipeline().Returns(
        [
            new AgentDefinition("analyst", "Analyst", ModelTier.SLM, 1, "analyze"),
            new AgentDefinition("writer", "Writer", ModelTier.LLM, 2, "write"),
        ]);

        var factory = Substitute.For<IChatClientFactory>();
        factory.CreateClient(Arg.Any<ModelTier>()).Returns(_ =>
            new TestChatClient(_ => "some output"));

        var store = CreateMockStore();
        var runner = new PipelineRunner(registry, factory, store);
        var result = await runner.RunAsync(new ScriptRequest("test input"));

        Assert.NotNull(result.RunId);
        await store.Received(1).StartRunAsync(Arg.Any<ScriptRequest>(), Arg.Any<CancellationToken>());
        await store.Received(2).SavePhaseAsync(Arg.Any<Guid>(), Arg.Any<PipelinePhaseRecord>(), Arg.Any<CancellationToken>());
        await store.Received(1).CompleteRunAsync(Arg.Any<Guid>(), true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MarksRunAsFailedOnException()
    {
        var registry = Substitute.For<IAgentRegistry>();
        registry.GetOrderedPipeline().Returns(
        [
            new AgentDefinition("agent", "Agent", ModelTier.SLM, 1, "prompt"),
        ]);

        var factory = Substitute.For<IChatClientFactory>();
        factory.CreateClient(Arg.Any<ModelTier>()).Returns(_ =>
            new TestChatClient(_ => throw new InvalidOperationException("boom")));

        var store = CreateMockStore();
        var runner = new PipelineRunner(registry, factory, store);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync(new ScriptRequest("input")));

        await store.Received(1).CompleteRunAsync(Arg.Any<Guid>(), false, Arg.Any<CancellationToken>());
    }
}
