using Microsoft.Extensions.AI;

namespace FilmScriptPipeline.Tests;

public sealed class TestChatClient : IChatClient
{
    private readonly Func<IEnumerable<ChatMessage>, string> _responder;

    public TestChatClient(string fixedResponse)
        : this(_ => fixedResponse) { }

    public TestChatClient(Func<IEnumerable<ChatMessage>, string> responder)
    {
        _responder = responder;
    }

    public void Dispose() { }

    public ChatClientMetadata Metadata { get; } = new("TestChatClient");

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var text = _responder(messages);
        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, text));
        return Task.FromResult(response);
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Streaming not supported in test client.");
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
}
