namespace Myout.Components.Pages;

public static class YouTubeVideoUrlValidator
{
    private static readonly HashSet<string> SupportedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com",
        "www.youtube.com",
        "m.youtube.com",
        "youtu.be"
    };

    public static string? GetError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Paste a YouTube video link to continue.";
        }

        return IsValid(value)
            ? null
            : "Enter a valid HTTPS link to one YouTube video. Playlists and channel links aren’t supported.";
    }

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmedValue = value.Trim();
        if (!Uri.TryCreate(trimmedValue, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || !SupportedHosts.Contains(uri.IdnHost)
            || !uri.IsDefaultPort
            || !string.IsNullOrEmpty(uri.UserInfo)
            || HasCredentials(trimmedValue)
            || !TryParseQuery(uri.Query, out var queryParameters))
        {
            return false;
        }

        var path = uri.AbsolutePath;
        if (path.Contains('%') || path.Contains("//", StringComparison.Ordinal))
        {
            return false;
        }

        var routePath = path.EndsWith("/", StringComparison.Ordinal) ? path[..^1] : path;
        var segments = routePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var isShortLink = string.Equals(uri.IdnHost, "youtu.be", StringComparison.OrdinalIgnoreCase);
        var videoId = string.Empty;

        if (isShortLink && segments.Length == 1)
        {
            videoId = segments[0];
        }
        else if (!isShortLink && segments.Length == 1
                 && string.Equals(segments[0], "watch", StringComparison.Ordinal))
        {
            if (!TryGetVideoId(queryParameters, out videoId))
            {
                return false;
            }
        }
        else if (!isShortLink && segments.Length == 2
                 && (string.Equals(segments[0], "shorts", StringComparison.Ordinal)
                     || string.Equals(segments[0], "embed", StringComparison.Ordinal)
                     || string.Equals(segments[0], "live", StringComparison.Ordinal)))
        {
            videoId = segments[1];
        }
        else
        {
            return false;
        }

        return IsValidVideoId(videoId) && !HasPlaylistParameter(queryParameters);
    }

    private static bool HasCredentials(string value)
    {
        var authorityStart = value.IndexOf("://", StringComparison.Ordinal);
        if (authorityStart < 0)
        {
            return true;
        }

        authorityStart += 3;
        var authorityEnd = value.IndexOfAny(['/', '?', '#'], authorityStart);
        if (authorityEnd < 0)
        {
            authorityEnd = value.Length;
        }

        return value.AsSpan(authorityStart, authorityEnd - authorityStart).Contains('@');
    }

    private static bool TryGetVideoId(
        IEnumerable<KeyValuePair<string, string>> queryParameters,
        out string videoId)
    {
        videoId = string.Empty;
        var videoIds = new List<string>();

        foreach (var parameter in queryParameters)
        {
            if (string.Equals(parameter.Key, "v", StringComparison.Ordinal))
            {
                videoIds.Add(parameter.Value);
            }
        }

        if (videoIds.Count != 1)
        {
            return false;
        }

        videoId = videoIds[0];
        return true;
    }

    private static bool HasPlaylistParameter(IEnumerable<KeyValuePair<string, string>> queryParameters)
    {
        return queryParameters.Any(parameter =>
            string.Equals(parameter.Key, "list", StringComparison.OrdinalIgnoreCase));
    }

    private static bool TryParseQuery(
        string query,
        out List<KeyValuePair<string, string>> queryParameters)
    {
        queryParameters = [];
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = part.IndexOf('=');
            var rawKey = separator < 0 ? part : part[..separator];
            var rawValue = separator < 0 ? string.Empty : part[(separator + 1)..];

            if (!HasValidEscapes(rawKey) || !HasValidEscapes(rawValue))
            {
                return false;
            }

            var key = Uri.UnescapeDataString(rawKey.Replace('+', ' '));
            var value = Uri.UnescapeDataString(rawValue.Replace('+', ' '));
            queryParameters.Add(new KeyValuePair<string, string>(key, value));
        }

        return true;
    }

    private static bool HasValidEscapes(string value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] != '%')
            {
                continue;
            }

            if (index + 2 >= value.Length
                || !Uri.IsHexDigit(value[index + 1])
                || !Uri.IsHexDigit(value[index + 2]))
            {
                return false;
            }

            index += 2;
        }

        return true;
    }

    private static bool IsValidVideoId(string videoId)
    {
        return videoId.Length == 11
               && videoId.All(character =>
                   character is >= 'a' and <= 'z'
                       or >= 'A' and <= 'Z'
                       or >= '0' and <= '9'
                       or '-'
                       or '_');
    }
}
