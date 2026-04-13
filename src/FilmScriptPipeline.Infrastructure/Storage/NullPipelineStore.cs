using FilmScriptPipeline.Domain;

namespace FilmScriptPipeline.Infrastructure.Storage;

public sealed class NullPipelineStore : IPipelineStore
{
    public Task<PipelineRunMetadata> StartRunAsync(ScriptRequest request, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new PipelineRunMetadata(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            Truncate(request.Input),
            RunStatus.Running,
            StepCount: 0));
    }

    public Task SavePhaseAsync(Guid runId, PipelinePhaseRecord phase, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task CompleteRunAsync(Guid runId, bool success, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<PipelineRunMetadata>> ListRunsAsync(int count = 20, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PipelineRunMetadata>>([]);

    public Task<IReadOnlyList<PipelinePhaseRecord>> GetRunPhasesAsync(Guid runId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PipelinePhaseRecord>>([]);

    public Task<PipelinePhaseRecord?> GetPhaseAsync(Guid runId, string agentName, CancellationToken cancellationToken = default)
        => Task.FromResult<PipelinePhaseRecord?>(null);

    private static string Truncate(string value, int maxLength = 200)
        => value.Length <= maxLength ? value : value[..maxLength];
}
