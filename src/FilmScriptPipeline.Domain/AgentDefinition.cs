namespace FilmScriptPipeline.Domain;

public sealed record AgentDefinition(
    string Name,
    string DisplayName,
    ModelTier ModelTier,
    int Order,
    string Instructions);
