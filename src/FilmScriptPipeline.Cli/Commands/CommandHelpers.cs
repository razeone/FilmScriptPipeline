using System.CommandLine;
using System.CommandLine.Parsing;
using FilmScriptPipeline.Application;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace FilmScriptPipeline.Cli.Commands;

internal static class CommandHelpers
{
    internal static Option<string?> InputOption() =>
        new("--input") { Description = "Inline text input for the agent" };

    internal static Option<string?> FileOption() =>
        new("--file") { Description = "Path to a file to use as input" };

    internal static Option<string?> OutputOption() =>
        new("--output") { Description = "Path to write the output file" };

    internal static Option<bool> VerboseOption() =>
        new("--verbose") { Description = "Show detailed output", DefaultValueFactory = _ => false };

    internal static async Task<string> ResolveInput(string? input, string? filePath)
    {
        string? fileContent = null;

        if (filePath is not null)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Input file not found: {filePath}");
            fileContent = await File.ReadAllTextAsync(filePath);
        }

        if (fileContent is not null && input is not null)
            return $"{input}\n\n---\n\nContenido del guión:\n\n{fileContent}";

        if (fileContent is not null)
            return fileContent;

        if (input is not null)
            return input;

        // Try reading from stdin if piped
        if (Console.IsInputRedirected)
            return await Console.In.ReadToEndAsync();

        throw new InvalidOperationException("Provide input via --input, --file, or stdin pipe.");
    }

    internal static async Task WriteOutput(string content, string? outputPath)
    {
        if (outputPath is not null)
        {
            await File.WriteAllTextAsync(outputPath, content);
            AnsiConsole.MarkupLine($"[green]Output written to:[/] {outputPath}");
        }
        else
        {
            AnsiConsole.WriteLine(content);
        }
    }

    internal static Command CreateAgentCommand(
        string name,
        string description,
        string agentName,
        ServiceProvider services)
    {
        var command = new Command(name) { Description = description };
        var inputOpt = InputOption();
        var fileOpt = FileOption();
        var outputOpt = OutputOption();

        command.Add(inputOpt);
        command.Add(fileOpt);
        command.Add(outputOpt);

        command.SetAction(async (ParseResult parseResult) =>
        {
            var input = parseResult.GetValue(inputOpt);
            var file = parseResult.GetValue(fileOpt);
            var output = parseResult.GetValue(outputOpt);

            var text = await ResolveInput(input, file);
            var runner = services.GetRequiredService<ISingleAgentRunner>();

            var result = await AnsiConsole.Status()
                .Spinner(Spinner.Known.Dots)
                .SpinnerStyle(Style.Parse("yellow"))
                .StartAsync($"Running {agentName}...", async _ =>
                    await runner.RunAsync(agentName, text));

            await WriteOutput(result, output);
        });

        return command;
    }
}
