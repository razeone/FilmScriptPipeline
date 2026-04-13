using FilmScriptPipeline.Domain;
using Microsoft.Extensions.AI;

namespace FilmScriptPipeline.Application;

public sealed class SingleAgentRunner(IAgentRegistry registry, IChatClientFactory clientFactory) : ISingleAgentRunner
{
    public async Task<string> RunAsync(string agentName, string input, CancellationToken cancellationToken = default)
    {
        var agentDef = registry.GetAgent(agentName);
        var client = clientFactory.CreateClient(agentDef.ModelTier);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, agentDef.Instructions),
            new(ChatRole.User, input)
        };

        var response = await client.GetResponseAsync(messages, cancellationToken: cancellationToken);
        return response.Text ?? string.Empty;
    }
}
