using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;

namespace FilmScriptPipeline.Cli.Commands;

internal static class RewriteCommand
{
    internal static Command Create(ServiceProvider services) =>
        CommandHelpers.CreateAgentCommand(
            "rewrite",
            "Run the Rewriter agent — fixes issues identified by validation",
            "rewriter",
            services);
}
