namespace GameChecklist.Core.Services;

/// <summary>
/// Validates external wiki links before passing them to ShellExecute.
/// </summary>
public static class UrlValidator
{
    /// <summary>
    /// Returns true only for absolute http:// or https:// URIs.
    /// </summary>
    public static bool IsSafeHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }
}
