using Azure.Data.Tables;
using Azure.Storage.Blobs;
using FilmScriptPipeline.Domain;
using FilmScriptPipeline.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace FilmScriptPipeline.Infrastructure.Storage;

public sealed class AzurePipelineStore : IPipelineStore
{
    private const string PartitionKey = "run";
    private const string RunEntityType = "run";
    private const string PhaseEntityType = "phase";

    private readonly TableClient _tableClient;
    private readonly BlobContainerClient _blobClient;
    private bool _initialized;

    public AzurePipelineStore(IOptions<StorageOptions> options)
    {
        var opts = options.Value;
        _tableClient = new TableClient(opts.ConnectionString, opts.TableName);
        _blobClient = new BlobContainerClient(opts.ConnectionString, opts.ContainerName);
    }

    public async Task<PipelineRunMetadata> StartRunAsync(ScriptRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var runId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var summary = Truncate(request.Input);

        var entity = new TableEntity(PartitionKey, runId.ToString())
        {
            ["EntityType"] = RunEntityType,
            ["CreatedAt"] = now,
            ["InputSummary"] = summary,
            ["Status"] = RunStatus.Running.ToString(),
            ["StepCount"] = 0
        };

        await _tableClient.AddEntityAsync(entity, cancellationToken);

        return new PipelineRunMetadata(runId, now, summary, RunStatus.Running, 0);
    }

    public async Task SavePhaseAsync(Guid runId, PipelinePhaseRecord phase, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        // Upload blob
        var blobPath = $"{runId}/{phase.Order:D2}-{phase.AgentName}.txt";
        var blobClient = _blobClient.GetBlobClient(blobPath);
        await blobClient.UploadAsync(BinaryData.FromString(phase.Output), overwrite: true, cancellationToken);

        // Upsert table entity
        var rowKey = $"{runId}_{phase.Order:D2}_{phase.AgentName}";
        var entity = new TableEntity(PartitionKey, rowKey)
        {
            ["EntityType"] = PhaseEntityType,
            ["RunId"] = runId.ToString(),
            ["AgentName"] = phase.AgentName,
            ["Order"] = phase.Order,
            ["StartedAt"] = phase.StartedAt,
            ["CompletedAt"] = phase.CompletedAt,
            ["BlobPath"] = blobPath
        };

        await _tableClient.UpsertEntityAsync(entity, cancellationToken: cancellationToken);

        // Update step count on run entity
        var runEntity = await _tableClient.GetEntityAsync<TableEntity>(PartitionKey, runId.ToString(), cancellationToken: cancellationToken);
        runEntity.Value["StepCount"] = (int)(runEntity.Value.GetInt32("StepCount") ?? 0) + 1;
        await _tableClient.UpdateEntityAsync(runEntity.Value, runEntity.Value.ETag, cancellationToken: cancellationToken);
    }

    public async Task CompleteRunAsync(Guid runId, bool success, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var response = await _tableClient.GetEntityAsync<TableEntity>(PartitionKey, runId.ToString(), cancellationToken: cancellationToken);
        var entity = response.Value;
        entity["Status"] = (success ? RunStatus.Completed : RunStatus.Failed).ToString();
        await _tableClient.UpdateEntityAsync(entity, entity.ETag, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<PipelineRunMetadata>> ListRunsAsync(int count = 20, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var runs = new List<PipelineRunMetadata>();

        await foreach (var entity in _tableClient.QueryAsync<TableEntity>(
            e => e.PartitionKey == PartitionKey && e.GetString("EntityType") == RunEntityType,
            cancellationToken: cancellationToken))
        {
            runs.Add(new PipelineRunMetadata(
                Guid.Parse(entity.RowKey!),
                entity.GetDateTimeOffset("CreatedAt") ?? DateTimeOffset.MinValue,
                entity.GetString("InputSummary") ?? string.Empty,
                Enum.Parse<RunStatus>(entity.GetString("Status") ?? "Running"),
                entity.GetInt32("StepCount") ?? 0));
        }

        return runs
            .OrderByDescending(r => r.CreatedAt)
            .Take(count)
            .ToList();
    }

    public async Task<IReadOnlyList<PipelinePhaseRecord>> GetRunPhasesAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var prefix = $"{runId}_";
        var phases = new List<PipelinePhaseRecord>();

        await foreach (var entity in _tableClient.QueryAsync<TableEntity>(
            e => e.PartitionKey == PartitionKey && e.GetString("EntityType") == PhaseEntityType && e.GetString("RunId") == runId.ToString(),
            cancellationToken: cancellationToken))
        {
            var blobPath = entity.GetString("BlobPath")!;
            var output = await DownloadBlobAsync(blobPath, cancellationToken);

            phases.Add(new PipelinePhaseRecord(
                runId,
                entity.GetString("AgentName")!,
                entity.GetInt32("Order") ?? 0,
                output,
                entity.GetDateTimeOffset("StartedAt") ?? DateTimeOffset.MinValue,
                entity.GetDateTimeOffset("CompletedAt") ?? DateTimeOffset.MinValue));
        }

        return phases.OrderBy(p => p.Order).ToList();
    }

    public async Task<PipelinePhaseRecord?> GetPhaseAsync(Guid runId, string agentName, CancellationToken cancellationToken = default)
    {
        var phases = await GetRunPhasesAsync(runId, cancellationToken);
        return phases.FirstOrDefault(p => p.AgentName.Equals(agentName, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<string> DownloadBlobAsync(string blobPath, CancellationToken cancellationToken)
    {
        var blobClient = _blobClient.GetBlobClient(blobPath);
        var response = await blobClient.DownloadContentAsync(cancellationToken);
        return response.Value.Content.ToString();
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized) return;
        await _tableClient.CreateIfNotExistsAsync(cancellationToken);
        await _blobClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        _initialized = true;
    }

    private static string Truncate(string value, int maxLength = 200)
        => value.Length <= maxLength ? value : value[..maxLength];
}
