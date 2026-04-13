using System.CommandLine;
using FilmScriptPipeline.Application;
using FilmScriptPipeline.Domain;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace FilmScriptPipeline.Cli.Commands;

internal static class InteractiveCommand
{
    internal static Command Create(ServiceProvider services)
    {
        var command = new Command("interactive") { Description = "Launch interactive REPL mode" };

        command.SetAction(async _ =>
        {
            var agentRunner = services.GetRequiredService<ISingleAgentRunner>();
            var pipelineRunner = services.GetRequiredService<IPipelineRunner>();
            var registry = services.GetRequiredService<IAgentRegistry>();

            AnsiConsole.Write(new FigletText("FilmScript").Color(Color.Yellow));
            AnsiConsole.MarkupLine("[bold]Interactive REPL[/] — Type [yellow]/help[/] for commands, [yellow]/quit[/] to exit.\n");

            string? lastInput = null;
            string? lastOutput = null;

            while (true)
            {
                var input = AnsiConsole.Ask<string>("[bold yellow]>[/]");

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                if (input.StartsWith('/'))
                {
                    var parts = input.Split(' ', 2, StringSplitOptions.TrimEntries);
                    var cmd = parts[0].ToLowerInvariant();
                    var arg = parts.Length > 1 ? parts[1] : null;

                    switch (cmd)
                    {
                        case "/quit" or "/exit":
                            AnsiConsole.MarkupLine("[grey]Adiós![/]");
                            return;

                        case "/help":
                            PrintHelp();
                            break;

                        case "/agents":
                            PrintAgents(registry);
                            break;

                        case "/agent" when arg is not null:
                            var agentInput = lastOutput ?? lastInput;
                            if (agentInput is null)
                            {
                                AnsiConsole.MarkupLine("[red]No input available. Enter text first or use /load.[/]");
                                break;
                            }
                            lastOutput = await RunAgent(agentRunner, arg, agentInput);
                            break;

                        case "/pipeline":
                            var pipeInput = lastOutput ?? lastInput;
                            if (pipeInput is null)
                            {
                                AnsiConsole.MarkupLine("[red]No input available. Enter text first or use /load.[/]");
                                break;
                            }
                            var result = await RunPipeline(pipelineRunner, pipeInput);
                            lastOutput = result;
                            break;

                        case "/load" when arg is not null:
                            if (!File.Exists(arg))
                            {
                                AnsiConsole.MarkupLine($"[red]File not found: {Markup.Escape(arg)}[/]");
                                break;
                            }
                            lastInput = await File.ReadAllTextAsync(arg);
                            lastOutput = null;
                            AnsiConsole.MarkupLine($"[green]Loaded {Markup.Escape(arg)} ({lastInput.Length} chars)[/]");
                            break;

                        case "/history":
                            if (lastInput is not null)
                                AnsiConsole.MarkupLine($"[grey]Last input:[/] {Markup.Escape(lastInput[..Math.Min(200, lastInput.Length)])}...");
                            if (lastOutput is not null)
                                AnsiConsole.MarkupLine($"[grey]Last output:[/] {Markup.Escape(lastOutput[..Math.Min(200, lastOutput.Length)])}...");
                            break;

                        default:
                            AnsiConsole.MarkupLine($"[red]Unknown command: {Markup.Escape(cmd)}. Type /help for available commands.[/]");
                            break;
                    }
                }
                else
                {
                    lastInput = input;
                    lastOutput = null;
                    AnsiConsole.MarkupLine("[green]Input set.[/] Use [yellow]/pipeline[/] to run full pipeline or [yellow]/agent <name>[/] for a specific agent.");
                }
            }
        });

        return command;
    }

    private static void PrintHelp()
    {
        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Command");
        table.AddColumn("Description");
        table.AddRow("/agent <name>", "Run a specific agent on current input");
        table.AddRow("/pipeline", "Run the full pipeline on current input");
        table.AddRow("/agents", "List available agents");
        table.AddRow("/load <file>", "Load input from a file");
        table.AddRow("/history", "Show last input/output");
        table.AddRow("/quit", "Exit interactive mode");
        AnsiConsole.Write(table);
    }

    private static void PrintAgents(IAgentRegistry registry)
    {
        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Order");
        table.AddColumn("Name");
        table.AddColumn("Display Name");
        table.AddColumn("Model Tier");

        foreach (var agent in registry.GetOrderedPipeline())
            table.AddRow(
                agent.Order.ToString(),
                $"[bold]{Markup.Escape(agent.Name)}[/]",
                Markup.Escape(agent.DisplayName),
                agent.ModelTier == ModelTier.SLM ? "[cyan]SLM[/]" : "[yellow]LLM[/]");

        AnsiConsole.Write(table);
    }

    private static async Task<string> RunAgent(ISingleAgentRunner runner, string agentName, string input)
    {
        return await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("yellow"))
            .StartAsync($"Running {agentName}...", async _ =>
            {
                var result = await runner.RunAsync(agentName, input);
                AnsiConsole.WriteLine(result);
                return result;
            });
    }

    private static async Task<string> RunPipeline(IPipelineRunner runner, string input)
    {
        return await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("yellow"))
            .StartAsync("Running pipeline...", async _ =>
            {
                var result = await runner.RunAsync(new ScriptRequest(input));
                foreach (var step in result.Steps)
                {
                    var panel = new Panel(Markup.Escape(step.Output))
                    {
                        Header = new PanelHeader($" {step.AgentName} ", Justify.Center),
                        Border = BoxBorder.Rounded
                    };
                    AnsiConsole.Write(panel);
                    AnsiConsole.WriteLine();
                }
                return result.FinalOutput;
            });
    }
}
