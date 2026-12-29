#nullable enable
using HBlog.Domain.Common.Exceptions;

namespace HBlog.Domain.ValueObjects;

/// <summary>A website's address as browsers send it in the Origin header, such as https://example.com.</summary>
public static class WebOrigin
{
    /// <summary>Accepts what people paste: a bare domain, or the address of any page.</summary>
    public static string Parse(string input)
    {
        var text = input.Trim();
        if (!text.Contains("://")) text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps
            || uri.UserInfo.Length > 0
            || uri.HostNameType == UriHostNameType.Dns && !uri.Host.Contains('.') && !uri.IsLoopback
            || uri.Host.Length > 253)
            throw new DomainException($"\"{input.Trim()}\" is not a website address. Use one like https://example.com");

        var host = uri.HostNameType == UriHostNameType.IPv6 ? uri.Host : uri.IdnHost;
        return $"{uri.Scheme}://{host.ToLowerInvariant()}{(uri.IsDefaultPort ? "" : ":" + uri.Port)}";
    }

    /// <summary>Someone's own computer, where they are still building their site.</summary>
    public static bool IsLocal(string origin) => Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback;
}
