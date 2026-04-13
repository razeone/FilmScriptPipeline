namespace FilmScriptPipeline.Domain;

public interface IAgentRegistry
{
    AgentDefinition GetAgent(string name);
    IReadOnlyList<AgentDefinition> GetAllAgents();
    IReadOnlyList<AgentDefinition> GetOrderedPipeline();
}
