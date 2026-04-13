using FilmScriptPipeline.Domain;

namespace FilmScriptPipeline.Application;

public interface IPipelineRunner
{
    Task<PipelineResult> RunAsync(ScriptRequest request, CancellationToken cancellationToken = default);
}
