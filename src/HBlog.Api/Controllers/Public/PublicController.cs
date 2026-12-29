using HBlog.Api.Authorization;
using HBlog.Api.Extensions;
using HBlog.Application.Queries.Public;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HBlog.Api.Controllers.Public;

/// <summary>
/// What people's own websites read. Read-only, and only published content. Websites that
/// nobody maintains depend on it, so changes here must never break an existing request.
/// </summary>
[ApiController]
[Route("v1")]
[RequireSiteKey]
[EnableCors(PublicApiExtensions.Name)]
[EnableRateLimiting(PublicApiExtensions.Name)]
[ApiExplorerSettings(GroupName = PublicApiExtensions.Name)]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
[Tags("Content")]
public class PublicController(IPublicReader reader) : ControllerBase
{
    private Guid SiteId => RequireSiteKeyAttribute.GetSiteId(HttpContext);

    /// <summary>Returns the site's name.</summary>
    [HttpGet("site")]
    [ProducesResponseType<PublicSiteDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicSiteDto>> GetSite(CancellationToken ct) => Cached(await reader.GetSiteAsync(SiteId, ct));

    /// <summary>Lists published posts, newest first, without their text.</summary>
    [HttpGet("posts")]
    [ProducesResponseType<PagedDto<PublicEntrySummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<PagedDto<PublicEntrySummaryDto>>> ListPosts([FromQuery] PublicListQuery query, CancellationToken ct)
        => ListAsync(EntryType.Post, query, ct);

    /// <summary>Returns one published post.</summary>
    [HttpGet("posts/{slug}")]
    [ProducesResponseType<PublicEntryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PublicEntryDto>> GetPost(string slug, CancellationToken ct) => GetAsync(EntryType.Post, slug, ct);

    /// <summary>Lists published galleries, newest first, without their photos.</summary>
    [HttpGet("galleries")]
    [ProducesResponseType<PagedDto<PublicEntrySummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<PagedDto<PublicEntrySummaryDto>>> ListGalleries([FromQuery] PublicListQuery query, CancellationToken ct)
        => ListAsync(EntryType.Gallery, query, ct);

    /// <summary>Returns one published gallery with its photos and videos.</summary>
    [HttpGet("galleries/{slug}")]
    [ProducesResponseType<PublicEntryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PublicEntryDto>> GetGallery(string slug, CancellationToken ct) => GetAsync(EntryType.Gallery, slug, ct);

    /// <summary>Lists the tags used by published posts and galleries.</summary>
    [HttpGet("tags")]
    [ProducesResponseType<IReadOnlyList<PublicTagDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicTagDto>>> ListTags(CancellationToken ct) => Cached(await reader.ListTagsAsync(SiteId, ct));

    private async Task<ActionResult<PagedDto<PublicEntrySummaryDto>>> ListAsync(EntryType type, PublicListQuery query, CancellationToken ct)
        => Cached(await reader.ListAsync(SiteId, type, query, ct));

    private async Task<ActionResult<PublicEntryDto>> GetAsync(EntryType type, string slug, CancellationToken ct)
        => await reader.GetAsync(SiteId, type, slug, ct) is { } entry
            ? Cached(entry)
            : Problem(statusCode: StatusCodes.Status404NotFound, detail: $"There is no published {type.ToString().ToLowerInvariant()} with the slug \"{slug}\".");

    /// <summary>A minute is short enough for new posts and takes the edge off pages that keep asking.</summary>
    private OkObjectResult Cached(object value)
    {
        Response.Headers.CacheControl = "public, max-age=60";
        return Ok(value);
    }
}
