using FilmScriptPipeline.Domain;
using Microsoft.Extensions.AI;

namespace FilmScriptPipeline.Application;

public sealed class PipelineRunner(IAgentRegistry registry, IChatClientFactory clientFactory, IPipelineStore store) : IPipelineRunner
{
    public async Task<PipelineResult> RunAsync(ScriptRequest request, CancellationToken cancellationToken = default)
    {
        var runMeta = await store.StartRunAsync(request, cancellationToken);
        var runId = runMeta.RunId;

        try
        {
            var agents = registry.GetOrderedPipeline();
            var steps = new List<PipelineStepResult>();
            var currentInput = request.Input;

            foreach (var agentDef in agents)
            {
                var phaseStart = DateTimeOffset.UtcNow;

                var client = clientFactory.CreateClient(agentDef.ModelTier);

                // Build context: system instructions + original input + all previous step outputs
                var messages = new List<ChatMessage>
                {
                    new(ChatRole.System, agentDef.Instructions),
                    new(ChatRole.User, $"Solicitud original:\n{request.Input}")
                };

                foreach (var previousStep in steps)
                {
                    messages.Add(new(ChatRole.Assistant, $"[{previousStep.AgentName}]:\n{previousStep.Output}"));
                }

                if (steps.Count > 0)
                {
                    messages.Add(new(ChatRole.User, $"Basándote en todo el contexto anterior, realiza tu tarea como {agentDef.DisplayName}."));
                }

                var response = await client.GetResponseAsync(messages, cancellationToken: cancellationToken);
                var output = response.Text ?? string.Empty;

                var phaseEnd = DateTimeOffset.UtcNow;

                await store.SavePhaseAsync(runId, new PipelinePhaseRecord(
                    runId, agentDef.Name, agentDef.Order, output, phaseStart, phaseEnd), cancellationToken);

                steps.Add(new PipelineStepResult(agentDef.Name, output));
                currentInput = output;
            }

            await store.CompleteRunAsync(runId, success: true, cancellationToken);
            return new PipelineResult(steps, currentInput, Success: true, RunId: runId);
        }
        catch
        {
            await store.CompleteRunAsync(runId, success: false, cancellationToken);
            throw;
        }
    }
}
