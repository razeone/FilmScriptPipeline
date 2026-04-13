using System.CommandLine;
using System.CommandLine.Parsing;
using FilmScriptPipeline.Application;
using FilmScriptPipeline.Domain;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace FilmScriptPipeline.Cli.Commands;

internal static class PipelineCommand
{
    internal static Command Create(ServiceProvider services)
    {
        var command = new Command("pipeline") { Description = "Run the full multi-agent pipeline (Analyst \u2192 Writer \u2192 Validator \u2192 Rewriter)" };
        var inputOpt = CommandHelpers.InputOption();
        var fileOpt = CommandHelpers.FileOption();
        var outputOpt = CommandHelpers.OutputOption();
        var verboseOpt = CommandHelpers.VerboseOption();

        command.Add(inputOpt);
        command.Add(fileOpt);
        command.Add(outputOpt);
        command.Add(verboseOpt);

        command.SetAction(async (ParseResult parseResult) =>
        {
            var input = parseResult.GetValue(inputOpt);
            var file = parseResult.GetValue(fileOpt);
            var output = parseResult.GetValue(outputOpt);
            var verbose = parseResult.GetValue(verboseOpt);

            var text = await CommandHelpers.ResolveInput(input, file);
            var runner = services.GetRequiredService<IPipelineRunner>();
            var registry = services.GetRequiredService<IAgentRegistry>();
            var agents = registry.GetOrderedPipeline();

            PipelineResult result;

            if (verbose)
            {
                result = await AnsiConsole.Progress()
                    .AutoClear(false)
                    .HideCompleted(false)
                    .Columns(
                        new TaskDescriptionColumn(),
                        new ProgressBarColumn(),
                        new SpinnerColumn())
                    .StartAsync(async ctx =>
                    {
                        var task = ctx.AddTask($"[bold]Pipeline ({agents.Count} agents)[/]", maxValue: agents.Count);
                        var pipelineResult = await runner.RunAsync(new ScriptRequest(text));

                        foreach (var step in pipelineResult.Steps)
                        {
                            task.Description = $"[green]\u2713[/] {step.AgentName}";
                            task.Increment(1);
                        }

                        return pipelineResult;
                    });

                AnsiConsole.WriteLine();
                foreach (var step in result.Steps)
                {
                    var panel = new Panel(Markup.Escape(step.Output))
                    {
                        Header = new PanelHeader($" {step.AgentName} ", Justify.Center),
                        Border = BoxBorder.Rounded,
                        Expand = true
                    };
                    AnsiConsole.Write(panel);
                    AnsiConsole.WriteLine();
                }
            }
            else
            {
                result = await AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots)
                    .SpinnerStyle(Style.Parse("yellow"))
                    .StartAsync("Running pipeline...", async _ =>
                        await runner.RunAsync(new ScriptRequest(text)));
            }

            await CommandHelpers.WriteOutput(result.FinalOutput, output);

            if (result.RunId.HasValue)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine($"[dim]Run saved:[/] [cyan]{result.RunId.Value}[/]");
                AnsiConsole.MarkupLine($"[dim]Use[/] [bold]show-run {result.RunId.Value}[/] [dim]to review phases.[/]");
            }
        });

        return command;
    }
}
