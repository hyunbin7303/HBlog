using System.Text.Json.Serialization;

namespace HBlog.Domain.Entities;

/// <summary>What a member may do on one site. Higher values include everything below them.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SiteRole>))]
public enum SiteRole
{
    /// <summary>Works on content.</summary>
    Editor = 1,

    /// <summary>Also manages the site's settings and members.</summary>
    Owner = 2,
}
