using FilmScriptPipeline.Domain;

namespace FilmScriptPipeline.Application;

public interface ISingleAgentRunner
{
    Task<string> RunAsync(string agentName, string input, CancellationToken cancellationToken = default);
}
