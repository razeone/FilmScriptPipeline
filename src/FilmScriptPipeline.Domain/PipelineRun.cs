namespace FilmScriptPipeline.Domain;

public enum RunStatus
{
    Running,
    Completed,
    Failed
}

public sealed record PipelineRunMetadata(
    Guid RunId,
    DateTimeOffset CreatedAt,
    string InputSummary,
    RunStatus Status,
    int StepCount);

public sealed record PipelinePhaseRecord(
    Guid RunId,
    string AgentName,
    int Order,
    string Output,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt);
