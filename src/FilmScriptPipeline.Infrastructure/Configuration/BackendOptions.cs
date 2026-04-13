namespace FilmScriptPipeline.Infrastructure.Configuration;

public sealed class BackendOptions
{
    public const string SectionName = "Backend";

    public string Type { get; set; } = "azure-openai";

    // Azure OpenAI
    public string? AzureOpenAIEndpoint { get; set; }
    public string? AzureOpenAIApiKey { get; set; }
    public string? AzureOpenAISlmDeployment { get; set; }
    public string? AzureOpenAILlmDeployment { get; set; }

    // Foundry
    public string? FoundryProjectEndpoint { get; set; }
    public string? FoundryApiKey { get; set; }
    public string? FoundrySlmDeployment { get; set; }
    public string? FoundryLlmDeployment { get; set; }

    // Foundry Dual (separate SLM/LLM endpoints)
    public string? SlmEndpoint { get; set; }
    public string? SlmApiKey { get; set; }
    public string? SlmModel { get; set; }
    public string? LlmEndpoint { get; set; }
    public string? LlmApiKey { get; set; }
    public string? LlmModel { get; set; }

    // Ollama
    public string? OllamaEndpoint { get; set; }
    public string? OllamaSlmModel { get; set; }
    public string? OllamaLlmModel { get; set; }
}
