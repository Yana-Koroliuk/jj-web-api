using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeChatClient : IChatClient
{
    private const string Insight = "This is a mock AI insight for testing.";

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return new ChatResponseUpdate(ChatRole.Assistant, Insight);
        await Task.CompletedTask;
    }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var response = new ChatResponse(
            new ChatMessage(ChatRole.Assistant, Insight));

        return Task.FromResult(response);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
