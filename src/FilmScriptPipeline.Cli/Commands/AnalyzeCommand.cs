using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;

namespace FilmScriptPipeline.Cli.Commands;

internal static class AnalyzeCommand
{
    internal static Command Create(ServiceProvider services) =>
        CommandHelpers.CreateAgentCommand(
            "analyze",
            "Run the Analyst agent — analyzes tone, style, characters, continuity",
            "analyst",
            services);
}
