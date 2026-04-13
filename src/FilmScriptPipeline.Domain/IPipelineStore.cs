namespace FilmScriptPipeline.Domain;

public interface IPipelineStore
{
    Task<PipelineRunMetadata> StartRunAsync(ScriptRequest request, CancellationToken cancellationToken = default);
    Task SavePhaseAsync(Guid runId, PipelinePhaseRecord phase, CancellationToken cancellationToken = default);
    Task CompleteRunAsync(Guid runId, bool success, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PipelineRunMetadata>> ListRunsAsync(int count = 20, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PipelinePhaseRecord>> GetRunPhasesAsync(Guid runId, CancellationToken cancellationToken = default);
    Task<PipelinePhaseRecord?> GetPhaseAsync(Guid runId, string agentName, CancellationToken cancellationToken = default);
}
