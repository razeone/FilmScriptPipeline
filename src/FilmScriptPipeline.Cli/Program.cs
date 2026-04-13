using System.CommandLine;
using FilmScriptPipeline.Application;
using FilmScriptPipeline.Cli.Commands;
using FilmScriptPipeline.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// ───────────────────────────────────────────────
// Load .env file into environment variables
// ───────────────────────────────────────────────

var envFile = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envFile))
{
    foreach (var line in File.ReadAllLines(envFile))
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            continue;
        var idx = trimmed.IndexOf('=');
        if (idx <= 0)
            continue;
        var key = trimmed[..idx].Trim();
        var value = trimmed[(idx + 1)..].Trim();
        Environment.SetEnvironmentVariable(key, value);
    }
}

// ───────────────────────────────────────────────
// Configuration
// ───────────────────────────────────────────────

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

// ───────────────────────────────────────────────
// DI Container
// ───────────────────────────────────────────────

var agentsDir = Path.Combine(AppContext.BaseDirectory, "agents");
if (!Directory.Exists(agentsDir))
    agentsDir = Path.Combine(Directory.GetCurrentDirectory(), "agents");

var services = new ServiceCollection()
    .AddApplication()
    .AddInfrastructure(configuration, agentsDir)
    .BuildServiceProvider();

// ───────────────────────────────────────────────
// CLI Root Command
// ───────────────────────────────────────────────

var rootCommand = new RootCommand("FilmScriptPipeline - Multi-agent film screenplay pipeline CLI");

rootCommand.Add(AnalyzeCommand.Create(services));
rootCommand.Add(WriteCommand.Create(services));
rootCommand.Add(ValidateCommand.Create(services));
rootCommand.Add(RewriteCommand.Create(services));
rootCommand.Add(PipelineCommand.Create(services));
rootCommand.Add(InteractiveCommand.Create(services));
rootCommand.Add(HistoryCommand.Create(services));
rootCommand.Add(ShowRunCommand.Create(services));

var config = new CommandLineConfiguration(rootCommand);
return await config.InvokeAsync(args);
