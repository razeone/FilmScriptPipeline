using Azure.AI.OpenAI;
using Azure.Identity;
using FilmScriptPipeline.Domain;
using FilmScriptPipeline.Infrastructure.Configuration;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace FilmScriptPipeline.Infrastructure.AI;

public sealed class ChatClientFactory(IOptions<BackendOptions> options) : IChatClientFactory
{
    private readonly BackendOptions _options = options.Value;

    public IChatClient CreateClient(ModelTier tier)
    {
        var isSlm = tier == ModelTier.SLM;

        return _options.Type.ToLowerInvariant() switch
        {
            "foundry-dual" => CreateFoundryDualClient(isSlm),
            "azure-openai" => CreateAzureOpenAIClient(isSlm),
            "foundry" => CreateFoundryClient(isSlm),
            "ollama" => CreateOllamaClient(isSlm),
            _ => throw new InvalidOperationException(
                $"Backend no soportado: '{_options.Type}'. Use: foundry-dual, azure-openai, foundry, ollama")
        };
    }

    private IChatClient CreateAzureOpenAIClient(bool isSlm)
    {
        var endpoint = _options.AzureOpenAIEndpoint
            ?? throw new InvalidOperationException("AZURE_OPENAI_ENDPOINT no está configurado.");

        var deploymentName = isSlm
            ? _options.AzureOpenAISlmDeployment ?? "gpt-4o-mini"
            : _options.AzureOpenAILlmDeployment ?? "gpt-4o";

        AzureOpenAIClient client = _options.AzureOpenAIApiKey is not null
            ? new(new Uri(endpoint), new ApiKeyCredential(_options.AzureOpenAIApiKey))
            : new(new Uri(endpoint), new DefaultAzureCredential());

        return client
            .GetChatClient(deploymentName)
            .AsIChatClient();
    }

    private IChatClient CreateFoundryDualClient(bool isSlm)
    {
        if (isSlm)
        {
            var endpoint = _options.SlmEndpoint
                ?? throw new InvalidOperationException("SLM_ENDPOINT no está configurado.");
            var apiKey = _options.SlmApiKey
                ?? throw new InvalidOperationException("SLM_API_KEY no está configurado.");
            var model = _options.SlmModel ?? "Phi-4";

            return new AzureOpenAIClient(
                    new Uri(endpoint.TrimEnd('/')),
                    new ApiKeyCredential(apiKey))
                .GetChatClient(model)
                .AsIChatClient();
        }
        else
        {
            var endpoint = _options.LlmEndpoint
                ?? throw new InvalidOperationException("LLM_ENDPOINT no está configurado.");
            var apiKey = _options.LlmApiKey
                ?? throw new InvalidOperationException("LLM_API_KEY no está configurado.");
            var model = _options.LlmModel ?? "gpt-5.3-chat";

            return new AzureOpenAIClient(
                    new Uri(endpoint),
                    new ApiKeyCredential(apiKey))
                .GetChatClient(model)
                .AsIChatClient();
        }
    }

    private IChatClient CreateFoundryClient(bool isSlm)
    {
        var endpoint = _options.FoundryProjectEndpoint
            ?? throw new InvalidOperationException("FOUNDRY_PROJECT_ENDPOINT no está configurado.");

        var deploymentName = isSlm
            ? _options.FoundrySlmDeployment ?? "gpt-4o-mini"
            : _options.FoundryLlmDeployment ?? "gpt-4o";

        AzureOpenAIClient client = _options.FoundryApiKey is not null
            ? new(new Uri(endpoint), new ApiKeyCredential(_options.FoundryApiKey))
            : new(new Uri(endpoint), new DefaultAzureCredential());

        return client
            .GetChatClient(deploymentName)
            .AsIChatClient();
    }

    private IChatClient CreateOllamaClient(bool isSlm)
    {
        var ollamaEndpoint = _options.OllamaEndpoint ?? "http://localhost:11434";

        var modelName = isSlm
            ? _options.OllamaSlmModel ?? "phi3:mini"
            : _options.OllamaLlmModel ?? "llama3.1:70b";

        var endpoint = $"{ollamaEndpoint.TrimEnd('/')}/v1";
        return new OpenAIClient(
                new ApiKeyCredential("ollama"),
                new OpenAIClientOptions { Endpoint = new Uri(endpoint) })
            .GetChatClient(modelName)
            .AsIChatClient();
    }
}
