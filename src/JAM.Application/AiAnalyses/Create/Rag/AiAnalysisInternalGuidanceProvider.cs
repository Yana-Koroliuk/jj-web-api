using System.Reflection;

namespace JAM.Application.AiAnalyses.Create.Rag;

internal sealed class AiAnalysisInternalGuidanceProvider
{
    private const string GuidancePathMarker = ".AiAnalyses.Create.Rag.Guidance.";
    private readonly Lazy<IReadOnlyList<AiAnalysisInternalGuidanceDocument>> _documents = new(LoadDocuments);

    public IReadOnlyList<AiAnalysisInternalGuidanceDocument> GetDocuments() => _documents.Value;

    private static IReadOnlyList<AiAnalysisInternalGuidanceDocument> LoadDocuments()
    {
        var assembly = typeof(AiAnalysisInternalGuidanceProvider).Assembly;
        var resourceNames = assembly
            .GetManifestResourceNames()
            .Where(name => name.Contains(GuidancePathMarker, StringComparison.Ordinal) && name.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var documents = new List<AiAnalysisInternalGuidanceDocument>(resourceNames.Count);

        foreach (var resourceName in resourceNames)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                continue;
            }

            using var reader = new StreamReader(stream);
            var content = reader.ReadToEnd().Trim();
            if (string.IsNullOrWhiteSpace(content))
            {
                continue;
            }

            var fileName = resourceName[(resourceName.LastIndexOf(GuidancePathMarker, StringComparison.Ordinal) + GuidancePathMarker.Length)..];
            var sourceId = fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                ? fileName[..^3]
                : fileName;
            var title = ExtractTitle(content, sourceId);

            documents.Add(new AiAnalysisInternalGuidanceDocument(sourceId, title, content));
        }

        return documents;
    }

    private static string ExtractTitle(string content, string fallback)
    {
        var firstLine = content
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstLine))
        {
            return fallback;
        }

        return firstLine.TrimStart('#', ' ').Trim();
    }
}
