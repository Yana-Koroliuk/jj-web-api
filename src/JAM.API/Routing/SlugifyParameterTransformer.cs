using System.Text.RegularExpressions;

namespace JAM.API.Routing;

public sealed class SlugifyParameterTransformer : IOutboundParameterTransformer
{
    private static readonly Regex PascalCaseRegex = new("([a-z])([A-Z])", RegexOptions.Compiled);

    public string? TransformOutbound(object? value)
    {
        if (value == null) { return null; }

        var str = value.ToString();

        if (string.IsNullOrEmpty(str)) { return null; }

        return PascalCaseRegex.Replace(value.ToString()!, "$1-$2").ToLowerInvariant();
    }
}
