using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;

namespace FilmScriptPipeline.Cli.Commands;

internal static class WriteCommand
{
    internal static Command Create(ServiceProvider services) =>
        CommandHelpers.CreateAgentCommand(
            "write",
            "Run the Writer agent — generates scenes, dialogue, worldbuilding",
            "writer",
            services);
}
