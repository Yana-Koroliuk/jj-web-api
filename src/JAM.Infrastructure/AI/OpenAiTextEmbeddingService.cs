using System.Net.Http.Json;
using System.Text.Json;
using JAM.Application.Abstractions.Ai;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using Microsoft.Extensions.Options;

namespace JAM.Infrastructure.AI;

internal sealed class OpenAiTextEmbeddingService(
    IHttpClientFactory httpClientFactory,
    IOptions<OpenAiOptions> openAiOptions) : ITextEmbeddingService
{
    private const string HttpClientName = "openai-embeddings";

    public async Task<IReadOnlyList<float>> GenerateEmbeddingAsync(string input, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new BadRequestException("Cannot generate an embedding for empty text.");
        }

        var options = openAiOptions.Value;
        var client = httpClientFactory.CreateClient(HttpClientName);
        var endpoint = $"{options.ApiBaseUrl.TrimEnd('/')}/embeddings";

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new
            {
                model = options.EmbeddingModelName,
                input,
                dimensions = options.EmbeddingDimensions,
                encoding_format = "float"
            })
        };

        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", options.ApiKey);

        using var response = await client.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new UpstreamDependencyException($"OpenAI embeddings request failed with status {(int)response.StatusCode}.");
        }

        using var document = JsonDocument.Parse(body);
        var embedding = document.RootElement
            .GetProperty("data")[0]
            .GetProperty("embedding")
            .EnumerateArray()
            .Select(x => x.GetSingle())
            .ToList();

        if (embedding.Count == 0)
        {
            throw new UpstreamDependencyException("OpenAI embeddings response did not contain an embedding.");
        }

        return embedding;
    }
}
