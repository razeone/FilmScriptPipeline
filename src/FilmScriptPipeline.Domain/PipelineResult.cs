namespace FilmScriptPipeline.Domain;

public sealed record PipelineStepResult(string AgentName, string Output);

public sealed record PipelineResult(
    IReadOnlyList<PipelineStepResult> Steps,
    string FinalOutput,
    bool Success,
    Guid? RunId = null);
