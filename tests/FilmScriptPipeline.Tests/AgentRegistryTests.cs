using FilmScriptPipeline.Domain;
using FilmScriptPipeline.Infrastructure.Agents;
using Xunit;

namespace FilmScriptPipeline.Tests;

public class AgentRegistryTests
{
    private static string FixturesPath =>
        Path.Combine(AppContext.BaseDirectory, "AgentFixtures");

    [Fact]
    public void LoadsAllAgentsFromDirectory()
    {
        var registry = new YamlAgentRegistry(FixturesPath);
        var agents = registry.GetAllAgents();

        Assert.Equal(2, agents.Count);
    }

    [Fact]
    public void AgentsAreOrderedByOrderField()
    {
        var registry = new YamlAgentRegistry(FixturesPath);
        var pipeline = registry.GetOrderedPipeline();

        Assert.Equal("test-agent", pipeline[0].Name);
        Assert.Equal("second-agent", pipeline[1].Name);
        Assert.Equal(1, pipeline[0].Order);
        Assert.Equal(2, pipeline[1].Order);
    }

    [Fact]
    public void GetAgentByNameIsCaseInsensitive()
    {
        var registry = new YamlAgentRegistry(FixturesPath);

        var agent = registry.GetAgent("Test-Agent");
        Assert.Equal("test-agent", agent.Name);
    }

    [Fact]
    public void GetAgentThrowsForUnknownName()
    {
        var registry = new YamlAgentRegistry(FixturesPath);

        Assert.Throws<KeyNotFoundException>(() => registry.GetAgent("nonexistent"));
    }

    [Fact]
    public void ThrowsForNonexistentDirectory()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            new YamlAgentRegistry("/nonexistent/path"));
    }

    [Fact]
    public void ParsesModelTierCorrectly()
    {
        var registry = new YamlAgentRegistry(FixturesPath);

        Assert.Equal(ModelTier.SLM, registry.GetAgent("test-agent").ModelTier);
        Assert.Equal(ModelTier.LLM, registry.GetAgent("second-agent").ModelTier);
    }

    [Fact]
    public void ParsesInstructionsFromYaml()
    {
        var registry = new YamlAgentRegistry(FixturesPath);
        var agent = registry.GetAgent("test-agent");

        Assert.Contains("Echo the input back", agent.Instructions);
    }
}
