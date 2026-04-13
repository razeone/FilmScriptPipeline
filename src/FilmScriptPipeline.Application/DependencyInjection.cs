using Microsoft.Extensions.DependencyInjection;

namespace FilmScriptPipeline.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IPipelineRunner, PipelineRunner>();
        services.AddSingleton<ISingleAgentRunner, SingleAgentRunner>();
        return services;
    }
}
