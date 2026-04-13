using Microsoft.Extensions.AI;

namespace FilmScriptPipeline.Domain;

public interface IChatClientFactory
{
    IChatClient CreateClient(ModelTier tier);
}
