namespace FilmScriptPipeline.Domain;

public sealed record ScriptRequest(
    string Input,
    string? Format = null,
    string? AgentName = null);
