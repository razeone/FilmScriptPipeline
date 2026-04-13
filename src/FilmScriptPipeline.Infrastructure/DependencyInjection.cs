using FilmScriptPipeline.Domain;
using FilmScriptPipeline.Infrastructure.AI;
using FilmScriptPipeline.Infrastructure.Agents;
using FilmScriptPipeline.Infrastructure.Configuration;
using FilmScriptPipeline.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FilmScriptPipeline.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string agentsDirectory)
    {
        services.Configure<BackendOptions>(opts =>
        {
            opts.Type = configuration["FILM_PIPELINE_BACKEND"] ?? "azure-openai";

            // Azure OpenAI
            opts.AzureOpenAIEndpoint = configuration["AZURE_OPENAI_ENDPOINT"];
            opts.AzureOpenAIApiKey = configuration["AZURE_OPENAI_API_KEY"];
            opts.AzureOpenAISlmDeployment = configuration["AZURE_OPENAI_SLM_DEPLOYMENT"];
            opts.AzureOpenAILlmDeployment = configuration["AZURE_OPENAI_LLM_DEPLOYMENT"];

            // Foundry
            opts.FoundryProjectEndpoint = configuration["FOUNDRY_PROJECT_ENDPOINT"];
            opts.FoundryApiKey = configuration["FOUNDRY_API_KEY"];
            opts.FoundrySlmDeployment = configuration["FOUNDRY_SLM_DEPLOYMENT"];
            opts.FoundryLlmDeployment = configuration["FOUNDRY_LLM_DEPLOYMENT"];

            // Foundry Dual
            opts.SlmEndpoint = configuration["SLM_ENDPOINT"];
            opts.SlmApiKey = configuration["SLM_API_KEY"];
            opts.SlmModel = configuration["SLM_MODEL"];
            opts.LlmEndpoint = configuration["LLM_ENDPOINT"];
            opts.LlmApiKey = configuration["LLM_API_KEY"];
            opts.LlmModel = configuration["LLM_MODEL"];

            // Ollama
            opts.OllamaEndpoint = configuration["OLLAMA_ENDPOINT"];
            opts.OllamaSlmModel = configuration["OLLAMA_SLM_MODEL"];
            opts.OllamaLlmModel = configuration["OLLAMA_LLM_MODEL"];
        });

        services.AddSingleton<IChatClientFactory, ChatClientFactory>();
        services.AddSingleton<IAgentRegistry>(new YamlAgentRegistry(agentsDirectory));

        // Storage: use Azure if connection string is present, otherwise no-op
        var storageConnectionString = configuration["AZURE_STORAGE_CONNECTION_STRING"];
        if (!string.IsNullOrWhiteSpace(storageConnectionString))
        {
            services.Configure<StorageOptions>(opts =>
            {
                opts.ConnectionString = storageConnectionString;
                opts.TableName = configuration["STORAGE_TABLE_NAME"] ?? "pipelineruns";
                opts.ContainerName = configuration["STORAGE_CONTAINER_NAME"] ?? "pipeline-outputs";
            });
            services.AddSingleton<IPipelineStore, AzurePipelineStore>();
        }
        else
        {
            services.AddSingleton<IPipelineStore, NullPipelineStore>();
        }

        return services;
    }
}
