using System.CommandLine;
using System.CommandLine.Parsing;
using FilmScriptPipeline.Domain;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace FilmScriptPipeline.Cli.Commands;

internal static class ShowRunCommand
{
    internal static Command Create(ServiceProvider services)
    {
        var command = new Command("show-run") { Description = "Display the output of each phase for a specific pipeline run" };

        var runIdArg = new Argument<string>("run-id") { Description = "The full GUID of the pipeline run" };
        var phaseOpt = new Option<string?>("--phase") { Description = "Show only a specific phase (agent name, e.g. writer)" };
        var outputOpt = CommandHelpers.OutputOption();

        command.Add(runIdArg);
        command.Add(phaseOpt);
        command.Add(outputOpt);

        command.SetAction(async (ParseResult parseResult) =>
        {
            var runIdStr = parseResult.GetValue(runIdArg);
            var phaseName = parseResult.GetValue(phaseOpt);
            var outputPath = parseResult.GetValue(outputOpt);

            if (!Guid.TryParse(runIdStr, out var runId))
            {
                AnsiConsole.MarkupLine("[red]Invalid run ID. Please provide a valid GUID.[/]");
                return;
            }

            var store = services.GetRequiredService<IPipelineStore>();

            if (phaseName is not null)
            {
                var phase = await store.GetPhaseAsync(runId, phaseName);
                if (phase is null)
                {
                    AnsiConsole.MarkupLine($"[red]Phase '{Markup.Escape(phaseName)}' not found for run {runIdStr}.[/]");
                    return;
                }

                if (outputPath is not null)
                {
                    await File.WriteAllTextAsync(outputPath, phase.Output);
                    AnsiConsole.MarkupLine($"[green]Phase output written to:[/] {Markup.Escape(outputPath)}");
                }
                else
                {
                    WritePhasePanel(phase);
                }
                return;
            }

            var phases = await store.GetRunPhasesAsync(runId);

            if (phases.Count == 0)
            {
                AnsiConsole.MarkupLine($"[yellow]No phases found for run {runIdStr}.[/]");
                return;
            }

            if (outputPath is not null)
            {
                var combined = string.Join("\n\n" + new string('─', 80) + "\n\n",
                    phases.Select(p => $"[{p.AgentName} — {p.CompletedAt:HH:mm:ss}]\n\n{p.Output}"));
                await File.WriteAllTextAsync(outputPath, combined);
                AnsiConsole.MarkupLine($"[green]All phases written to:[/] {Markup.Escape(outputPath)}");
                return;
            }

            AnsiConsole.MarkupLine($"[bold]Run:[/] {runIdStr}");
            AnsiConsole.MarkupLine($"[bold]Phases:[/] {phases.Count}\n");

            foreach (var phase in phases)
            {
                WritePhasePanel(phase);
                AnsiConsole.WriteLine();
            }
        });

        return command;
    }

    private static void WritePhasePanel(PipelinePhaseRecord phase)
    {
        var duration = phase.CompletedAt - phase.StartedAt;
        var header = $" {phase.AgentName} (#{phase.Order}) — {duration.TotalSeconds:F1}s ";

        var panel = new Panel(Markup.Escape(phase.Output))
        {
            Header = new PanelHeader(header, Justify.Center),
            Border = BoxBorder.Rounded,
            Expand = true
        };
        AnsiConsole.Write(panel);
    }
}
