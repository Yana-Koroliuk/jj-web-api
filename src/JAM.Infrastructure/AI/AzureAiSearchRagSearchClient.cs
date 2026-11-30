using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JAM.Application.Abstractions.Ai;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using Microsoft.Extensions.Options;

namespace JAM.Infrastructure.AI;

internal sealed class AzureAiSearchRagSearchClient(
    IHttpClientFactory httpClientFactory,
    IOptions<RagOptions> ragOptions,
    IOptions<OpenAiOptions> openAiOptions) : IAiAnalysisRagSearchClient
{
    private const string HttpClientName = "azure-ai-search-rag";
    private const string VectorProfileName = "content-vector-profile";
    private const string VectorAlgorithmName = "content-hnsw";
    private bool _indexEnsured;

    public async Task EnsureIndexAsync(CancellationToken cancellationToken)
    {
        if (_indexEnsured)
        {
            return;
        }

        var options = ragOptions.Value.AzureSearch;
        var client = CreateClient();
        var endpoint = BuildIndexEndpoint(options);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        AddApiKey(getRequest, options.AdminKey);
        using var getResponse = await client.SendAsync(getRequest, cancellationToken);

        if (getResponse.IsSuccessStatusCode)
        {
            _indexEnsured = true;
            return;
        }

        if (getResponse.StatusCode != HttpStatusCode.NotFound)
        {
            throw new UpstreamDependencyException($"Azure AI Search index check failed with status {(int)getResponse.StatusCode}.");
        }

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, endpoint)
        {
            Content = JsonContent.Create(BuildIndexDefinition(options, openAiOptions.Value.EmbeddingDimensions))
        };

        AddApiKey(putRequest, options.AdminKey);

        using var putResponse = await client.SendAsync(putRequest, cancellationToken);
        if (!putResponse.IsSuccessStatusCode)
        {
            throw new UpstreamDependencyException($"Azure AI Search index creation failed with status {(int)putResponse.StatusCode}.");
        }

        _indexEnsured = true;
    }

    public async Task UpsertDocumentsAsync(IReadOnlyCollection<RagSearchDocument> documents, CancellationToken cancellationToken)
    {
        if (documents.Count == 0)
        {
            return;
        }

        var options = ragOptions.Value.AzureSearch;
        var client = CreateClient();
        var endpoint = $"{options.Endpoint.TrimEnd('/')}/indexes/{Uri.EscapeDataString(options.IndexName)}/docs/index?api-version={options.ApiVersion}";

        var values = documents.Select(document => new Dictionary<string, object?>
        {
            ["@search.action"] = "mergeOrUpload",
            ["id"] = document.Id,
            ["userId"] = document.UserId.ToString("D"),
            ["kind"] = document.Kind.ToString(),
            ["sourceId"] = document.SourceId,
            ["journalId"] = document.JournalId,
            ["title"] = document.Title,
            ["content"] = document.Content,
            ["createdOn"] = document.CreatedOn,
            ["tags"] = document.Tags,
            ["contentVector"] = document.ContentVector
        }).ToList();

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new Dictionary<string, object?>
            {
                ["value"] = values
            })
        };

        AddApiKey(request, options.AdminKey);

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new UpstreamDependencyException($"Azure AI Search document upsert failed with status {(int)response.StatusCode}.");
        }
    }

    public async Task<IReadOnlyList<RagSearchResult>> SearchAsync(RagSearchRequest request, CancellationToken cancellationToken)
    {
        var options = ragOptions.Value.AzureSearch;
        var client = CreateClient();
        var endpoint = $"{options.Endpoint.TrimEnd('/')}/indexes/{Uri.EscapeDataString(options.IndexName)}/docs/search?api-version={options.ApiVersion}";
        
        var searchBody = new Dictionary<string, object?>
        {
            ["search"] = ClipSearchText(request.QueryText),
            ["queryType"] = options.SemanticSearchEnabled ? "semantic" : "simple",
            ["top"] = request.Top,
            ["select"] = "id,kind,sourceId,journalId,title,content,createdOn,tags",
            ["filter"] = BuildFilter(request),
            ["vectorQueries"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["kind"] = "vector",
                    ["vector"] = request.QueryEmbedding,
                    ["fields"] = "contentVector",
                    ["k"] = request.KNearestNeighbors
                }
            }
        };

        if (options.SemanticSearchEnabled)
        {
            searchBody["semanticConfiguration"] = options.SemanticConfigurationName;
            searchBody["queryLanguage"] = "en-us";
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(searchBody)
        };

        AddApiKey(httpRequest, options.AdminKey);

        using var response = await client.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new UpstreamDependencyException($"Azure AI Search query failed with status {(int)response.StatusCode}.");
        }

        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("value", out var values))
        {
            return [];
        }

        var results = new List<RagSearchResult>();
        foreach (var value in values.EnumerateArray())
        {
            if (!Enum.TryParse<RagDocumentKind>(value.GetProperty("kind").GetString(), out var kind))
            {
                continue;
            }

            var journalId = value.TryGetProperty("journalId", out var journalIdElement) && journalIdElement.ValueKind == JsonValueKind.Number
                ? journalIdElement.GetInt32()
                : (int?)null;
            var tags = value.TryGetProperty("tags", out var tagsElement) && tagsElement.ValueKind == JsonValueKind.Array
                ? tagsElement.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!).ToList()
                : [];

            double score = 0;
            if (options.SemanticSearchEnabled && value.TryGetProperty("@search.rerankerScore", out var rerankerScore) && rerankerScore.ValueKind == JsonValueKind.Number)
            {
                score = rerankerScore.GetDouble();
            }
            else if (value.TryGetProperty("@search.score", out var searchScore) && searchScore.ValueKind == JsonValueKind.Number)
            {
                score = searchScore.GetDouble();
            }

            results.Add(new RagSearchResult(
                value.GetProperty("id").GetString() ?? string.Empty,
                kind,
                value.GetProperty("sourceId").GetString() ?? string.Empty,
                journalId,
                value.GetProperty("title").GetString() ?? string.Empty,
                value.GetProperty("content").GetString() ?? string.Empty,
                value.GetProperty("createdOn").GetDateTimeOffset(),
                tags,
                score));
        }

        return results;
    }

    private HttpClient CreateClient() => httpClientFactory.CreateClient(HttpClientName);

    private static string BuildIndexEndpoint(AzureSearchRagOptions options)
    {
        return $"{options.Endpoint.TrimEnd('/')}/indexes/{Uri.EscapeDataString(options.IndexName)}?api-version={options.ApiVersion}";
    }

    private static void AddApiKey(HttpRequestMessage request, string apiKey)
    {
        request.Headers.Add("api-key", apiKey);
    }

    private static object BuildIndexDefinition(AzureSearchRagOptions options, int vectorDimensions)
    {
        var fields = new List<object>
        {
            new Dictionary<string, object?> { ["name"] = "id", ["type"] = "Edm.String", ["key"] = true, ["searchable"] = false, ["filterable"] = true, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "userId", ["type"] = "Edm.String", ["searchable"] = false, ["filterable"] = true, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "kind", ["type"] = "Edm.String", ["searchable"] = false, ["filterable"] = true, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "sourceId", ["type"] = "Edm.String", ["searchable"] = false, ["filterable"] = true, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "journalId", ["type"] = "Edm.Int32", ["searchable"] = false, ["filterable"] = true, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "title", ["type"] = "Edm.String", ["searchable"] = true, ["filterable"] = false, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "content", ["type"] = "Edm.String", ["searchable"] = true, ["filterable"] = false, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "createdOn", ["type"] = "Edm.DateTimeOffset", ["searchable"] = false, ["filterable"] = true, ["sortable"] = true, ["facetable"] = false },
            new Dictionary<string, object?> { ["name"] = "tags", ["type"] = "Collection(Edm.String)", ["searchable"] = true, ["filterable"] = true, ["sortable"] = false, ["facetable"] = false },
            new Dictionary<string, object?>
            {
                ["name"] = "contentVector",
                ["type"] = "Collection(Edm.Single)",
                ["searchable"] = true,
                ["retrievable"] = false,
                ["filterable"] = false,
                ["sortable"] = false,
                ["facetable"] = false,
                ["dimensions"] = vectorDimensions,
                ["vectorSearchProfile"] = VectorProfileName
            }
        };

        var indexDefinition = new Dictionary<string, object?>
        {
            ["name"] = options.IndexName,
            ["fields"] = fields,
            ["vectorSearch"] = new Dictionary<string, object?>
            {
                ["algorithms"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["name"] = VectorAlgorithmName,
                        ["kind"] = "hnsw",
                        ["hnswParameters"] = new Dictionary<string, object?>
                        {
                            ["metric"] = "cosine"
                        }
                    }
                },
                ["profiles"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["name"] = VectorProfileName,
                        ["algorithm"] = VectorAlgorithmName
                    }
                }
            }
        };

        if (options.SemanticSearchEnabled)
        {
            indexDefinition["semantic"] = new Dictionary<string, object?>
            {
                ["configurations"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["name"] = options.SemanticConfigurationName,
                        ["prioritizedFields"] = new Dictionary<string, object?>
                        {
                            ["titleField"] = new Dictionary<string, object?> { ["fieldName"] = "title" },
                            ["contentFields"] = new object[]
                            {
                                new Dictionary<string, object?> { ["fieldName"] = "content" }
                            },
                            ["keywordsFields"] = new object[]
                            {
                                new Dictionary<string, object?> { ["fieldName"] = "tags" }
                            }
                        }
                    }
                }
            };
        }

        return indexDefinition;
    }

    private static string BuildFilter(RagSearchRequest request)
    {
        var filters = new List<string>
        {
            $"userId eq '{request.UserId:D}'",
            $"kind eq '{request.Kind}'"
        };

        if (request.JournalId.HasValue)
        {
            filters.Add(request.JournalFilterMode switch
            {
                RagJournalFilterMode.IncludeJournal => $"journalId eq {request.JournalId.Value}",
                RagJournalFilterMode.ExcludeJournal => $"journalId ne {request.JournalId.Value}",
                _ => string.Empty
            });
        }

        if (request.ExcludedSourceId.HasValue)
        {
            filters.Add($"sourceId ne '{request.ExcludedSourceId.Value}'");
        }

        return string.Join(" and ", filters.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    private static string ClipSearchText(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= 1000 ? trimmed : trimmed[..1000];
    }
}
