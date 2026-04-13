using FilmScriptPipeline.Domain;
using FilmScriptPipeline.Infrastructure.Storage;
using Xunit;

namespace FilmScriptPipeline.Tests;

public class NullPipelineStoreTests
{
    private readonly NullPipelineStore _store = new();

    [Fact]
    public async Task StartRunAsync_ReturnsMetadataWithRunId()
    {
        var result = await _store.StartRunAsync(new ScriptRequest("some input"));

        Assert.NotEqual(Guid.Empty, result.RunId);
        Assert.Equal(RunStatus.Running, result.Status);
        Assert.Equal(0, result.StepCount);
    }

    [Fact]
    public async Task SavePhaseAsync_DoesNotThrow()
    {
        var phase = new PipelinePhaseRecord(Guid.NewGuid(), "agent", 1, "output", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        await _store.SavePhaseAsync(Guid.NewGuid(), phase);
    }

    [Fact]
    public async Task CompleteRunAsync_DoesNotThrow()
    {
        await _store.CompleteRunAsync(Guid.NewGuid(), true);
    }

    [Fact]
    public async Task ListRunsAsync_ReturnsEmpty()
    {
        var result = await _store.ListRunsAsync();
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRunPhasesAsync_ReturnsEmpty()
    {
        var result = await _store.GetRunPhasesAsync(Guid.NewGuid());
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetPhaseAsync_ReturnsNull()
    {
        var result = await _store.GetPhaseAsync(Guid.NewGuid(), "writer");
        Assert.Null(result);
    }
}
