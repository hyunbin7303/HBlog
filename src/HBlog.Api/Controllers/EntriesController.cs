using HBlog.Api.Authorization;
using HBlog.Application.Commands.Entries;
using HBlog.Application.Queries.Entries;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HBlog.Api.Controllers;

/// <summary>Managing a site's posts and galleries, including drafts.</summary>
[Authorize]
public class EntriesController(IMediator mediator) : BaseApiController
{
    /// <summary>Lists entries, newest first.</summary>
    [HttpGet("sites/{siteId:guid}/entries")]
    [RequireSiteRole(SiteRole.Editor)]
    public Task<PagedDto<EntrySummaryDto>> List(Guid siteId, [FromQuery] EntryListQuery query, CancellationToken ct)
        => mediator.Send(new GetEntriesQuery(siteId, query), ct);

    [HttpGet("sites/{siteId:guid}/entries/{entryId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<EntryDto>> Get(Guid siteId, Guid entryId, CancellationToken ct)
        => ToResponse(await mediator.Send(new GetEntryQuery(siteId, entryId), ct));

    /// <summary>Creates a draft.</summary>
    [HttpPost("sites/{siteId:guid}/entries")]
    [RequireSiteRole(SiteRole.Editor)]
    [ProducesResponseType<EntryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EntryDto>> Create(Guid siteId, EntryCreateDto entry, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateEntryCommand(siteId, User.GetUserId(), entry), ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { siteId, entryId = result.Value.Id }, result.Value)
            : Failure(result.Error, result.Message);
    }

    [HttpPut("sites/{siteId:guid}/entries/{entryId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<EntryDto>> Update(Guid siteId, Guid entryId, EntrySaveDto entry, CancellationToken ct)
        => ToResponse(await mediator.Send(new UpdateEntryCommand(siteId, entryId, entry), ct));

    [HttpPost("sites/{siteId:guid}/entries/{entryId:guid}/publish")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<EntryDto>> Publish(Guid siteId, Guid entryId, CancellationToken ct)
        => ToResponse(await mediator.Send(new SetEntryPublishedCommand(siteId, entryId, true), ct));

    /// <summary>Turns a published entry back into a draft.</summary>
    [HttpPost("sites/{siteId:guid}/entries/{entryId:guid}/unpublish")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<EntryDto>> Unpublish(Guid siteId, Guid entryId, CancellationToken ct)
        => ToResponse(await mediator.Send(new SetEntryPublishedCommand(siteId, entryId, false), ct));

    /// <summary>Deletes an entry permanently.</summary>
    [HttpDelete("sites/{siteId:guid}/entries/{entryId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult> Delete(Guid siteId, Guid entryId, CancellationToken ct)
        => ToResponse(await mediator.Send(new DeleteEntryCommand(siteId, entryId), ct));

    [HttpGet("sites/{siteId:guid}/tags")]
    [RequireSiteRole(SiteRole.Editor)]
    public Task<IReadOnlyList<TagDto>> ListTags(Guid siteId, CancellationToken ct)
        => mediator.Send(new GetTagsQuery(siteId), ct);

    /// <summary>Removes a tag from the site and from every entry that uses it.</summary>
    [HttpDelete("sites/{siteId:guid}/tags/{tagId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult> DeleteTag(Guid siteId, Guid tagId, CancellationToken ct)
        => ToResponse(await mediator.Send(new DeleteTagCommand(siteId, tagId), ct));
}
