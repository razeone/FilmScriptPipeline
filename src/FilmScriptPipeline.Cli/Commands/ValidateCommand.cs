using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;

namespace FilmScriptPipeline.Cli.Commands;

internal static class ValidateCommand
{
    internal static Command Create(ServiceProvider services) =>
        CommandHelpers.CreateAgentCommand(
            "validate",
            "Run the Validator agent — checks coherence, detects contradictions",
            "validator",
            services);
}
