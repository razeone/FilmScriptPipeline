namespace FilmScriptPipeline.Infrastructure.Configuration;

public sealed class StorageOptions
{
    public string? ConnectionString { get; set; }
    public string TableName { get; set; } = "pipelineruns";
    public string ContainerName { get; set; } = "pipeline-outputs";
}
