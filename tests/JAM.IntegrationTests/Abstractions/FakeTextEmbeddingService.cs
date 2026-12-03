using JAM.Application.Abstractions.Ai;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeTextEmbeddingService : ITextEmbeddingService
{
    public Task<IReadOnlyList<float>> GenerateEmbeddingAsync(string input, CancellationToken cancellationToken)
    {
        var vector = new float[16];
        var hash = StringComparer.Ordinal.GetHashCode(input);

        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] = ((hash >> (i % 8)) & 0xFF) / 255f;
        }

        return Task.FromResult<IReadOnlyList<float>>(vector);
    }
}
