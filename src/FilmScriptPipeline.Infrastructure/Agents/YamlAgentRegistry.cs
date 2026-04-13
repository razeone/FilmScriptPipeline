using FilmScriptPipeline.Domain;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace FilmScriptPipeline.Infrastructure.Agents;

public sealed class YamlAgentRegistry : IAgentRegistry
{
    private readonly Dictionary<string, AgentDefinition> _agents = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<AgentDefinition> _orderedPipeline;

    public YamlAgentRegistry(string agentsDirectory)
    {
        if (!Directory.Exists(agentsDirectory))
            throw new DirectoryNotFoundException($"Agents directory not found: {agentsDirectory}");

        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        foreach (var file in Directory.GetFiles(agentsDirectory, "*.yaml"))
        {
            var yaml = File.ReadAllText(file);
            var dto = deserializer.Deserialize<AgentYamlDto>(yaml);

            var modelTier = Enum.Parse<ModelTier>(dto.ModelTier, ignoreCase: true);
            var definition = new AgentDefinition(
                dto.Name,
                dto.DisplayName,
                modelTier,
                dto.Order,
                dto.Instructions);

            if (!_agents.TryAdd(definition.Name, definition))
                throw new InvalidOperationException($"Duplicate agent name: '{definition.Name}' in {file}");
        }

        _orderedPipeline = [.. _agents.Values.OrderBy(a => a.Order)];

        if (_orderedPipeline.Count == 0)
            throw new InvalidOperationException($"No agent definitions found in: {agentsDirectory}");
    }

    public AgentDefinition GetAgent(string name)
    {
        return _agents.TryGetValue(name, out var agent)
            ? agent
            : throw new KeyNotFoundException($"Agent not found: '{name}'. Available: {string.Join(", ", _agents.Keys)}");
    }

    public IReadOnlyList<AgentDefinition> GetAllAgents() => _orderedPipeline;

    public IReadOnlyList<AgentDefinition> GetOrderedPipeline() => _orderedPipeline;

    private sealed class AgentYamlDto
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string ModelTier { get; set; } = "SLM";
        public int Order { get; set; }
        public string Instructions { get; set; } = string.Empty;
    }
}
