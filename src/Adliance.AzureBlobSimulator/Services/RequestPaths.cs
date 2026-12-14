using Microsoft.AspNetCore.Http.Features;

namespace Adliance.AzureBlobSimulator.Services;

/// <summary>
/// Access to the request path as the client sent it. ASP.NET Core decodes <see cref="HttpRequest.Path"/>, but leaves
/// "%2F" encoded, because decoding it would change the path segments. Azure clients (e.g. AzCopy) do encode the "/"
/// in blob names as "%2F", so blob lookups have to work on the raw request target instead.
/// </summary>
public static class RequestPaths
{
    /// <summary>
    /// Returns the path encoded exactly as it is in the URI, without the query string.
    /// </summary>
    public static string GetEncodedPath(HttpRequest request)
    {
        var rawTarget = request.HttpContext.Features.Get<IHttpRequestFeature>()?.RawTarget;

        if (string.IsNullOrEmpty(rawTarget))
        {
            // no raw target available (e.g. a request created in code), the decoded path is the best we have
            return request.PathBase.Add(request.Path).Value ?? "";
        }

        // absolute-form request target (e.g. "http://host/account/container"), only the path is relevant
        if (!rawTarget.StartsWith('/') && Uri.TryCreate(rawTarget, UriKind.Absolute, out var uri))
        {
            return uri.AbsolutePath;
        }

        var queryStart = rawTarget.IndexOf('?');
        return queryStart >= 0 ? rawTarget[..queryStart] : rawTarget;
    }

    /// <summary>
    /// Returns the path segments, fully decoded (including "%2F"), without empty segments.
    /// </summary>
    public static string[] GetDecodedSegments(HttpRequest request)
    {
        var rawTarget = request.HttpContext.Features.Get<IHttpRequestFeature>()?.RawTarget;

        // decode the raw path exactly once, so "%2F" becomes "/" and "%252F" stays a literal "%2F"
        var path = string.IsNullOrEmpty(rawTarget)
            ? request.Path.Value ?? ""
            : Uri.UnescapeDataString(GetEncodedPath(request));

        return path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Removes the account segment (path-style URLs: "/account/container/blob") from the request path and sets the
    /// remaining, fully decoded path, so routing sees blob names with "/" instead of "%2F".
    /// </summary>
    /// <returns>The first path segment, which is the account if <paramref name="expectedAccount"/> is null or matches it.</returns>
    public static string? RemoveAccountSegment(HttpRequest request, string? expectedAccount = null)
    {
        var segments = GetDecodedSegments(request);
        string? account = null;

        if (segments.Length >= 1 && (expectedAccount == null || segments[0].Equals(expectedAccount)))
        {
            account = segments[0];
            segments = segments[1..];
        }

        // the PathString constructor takes the decoded value (implicit string conversion would URL-decode again)
        request.Path = new PathString("/" + string.Join('/', segments));
        return account;
    }
}
