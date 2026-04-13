using System.CommandLine;
using System.CommandLine.Parsing;
using FilmScriptPipeline.Domain;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace FilmScriptPipeline.Cli.Commands;

internal static class HistoryCommand
{
    internal static Command Create(ServiceProvider services)
    {
        var command = new Command("history") { Description = "List recent pipeline runs stored in Azure Storage" };

        var countOpt = new Option<int>("--count")
        {
            Description = "Number of recent runs to display",
            DefaultValueFactory = _ => 20
        };
        command.Add(countOpt);

        command.SetAction(async (ParseResult parseResult) =>
        {
            var count = parseResult.GetValue(countOpt);
            var store = services.GetRequiredService<IPipelineStore>();

            var runs = await store.ListRunsAsync(count);

            if (runs.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No pipeline runs found.[/]");
                return;
            }

            var table = new Table()
                .Border(TableBorder.Rounded)
                .AddColumn("[bold]Run ID[/]")
                .AddColumn("[bold]Date[/]")
                .AddColumn("[bold]Status[/]")
                .AddColumn("[bold]Phases[/]")
                .AddColumn("[bold]Input Summary[/]");

            foreach (var run in runs)
            {
                var shortId = run.RunId.ToString()[..8];
                var statusColor = run.Status switch
                {
                    RunStatus.Completed => "green",
                    RunStatus.Failed => "red",
                    _ => "yellow"
                };

                var summary = run.InputSummary.Length > 60
                    ? run.InputSummary[..60] + "..."
                    : run.InputSummary;

                table.AddRow(
                    $"[cyan]{Markup.Escape(shortId)}[/]",
                    Markup.Escape(run.CreatedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm")),
                    $"[{statusColor}]{run.Status}[/]",
                    run.StepCount.ToString(),
                    Markup.Escape(summary.ReplaceLineEndings(" ")));
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine($"\n[dim]Showing {runs.Count} run(s). Use 'show-run <full-run-id>' to view details.[/]");
        });

        return command;
    }
}
