using HBlog.Api.Authorization;
using HBlog.Application.Commands.Sites;
using HBlog.Application.Queries.Sites;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HBlog.Api.Controllers;

[Authorize]
public class SitesController(IMediator mediator) : BaseApiController
{
    /// <summary>Lists the sites the signed-in user belongs to.</summary>
    [HttpGet("sites")]
    public Task<IReadOnlyList<SiteDto>> GetMine(CancellationToken ct)
        => mediator.Send(new GetMySitesQuery(User.GetUserId()), ct);

    /// <summary>Creates a site owned by the signed-in user.</summary>
    [HttpPost("sites")]
    [ProducesResponseType<SiteDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SiteDto>> Create(SiteSaveDto site, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateSiteCommand(User.GetUserId(), site), ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { siteId = result.Value.Id }, result.Value)
            : Failure(result.Error, result.Message);
    }

    [HttpGet("sites/{siteId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<SiteDto>> Get(Guid siteId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetSiteQuery(siteId, User.GetUserId()), ct);
        return result.IsSuccess ? result.Value : Failure(result.Error, result.Message);
    }

    [HttpPut("sites/{siteId:guid}")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult> Update(Guid siteId, SiteSaveDto site, CancellationToken ct)
        => ToResponse(await mediator.Send(new UpdateSiteCommand(siteId, site), ct));

    [HttpGet("sites/{siteId:guid}/members")]
    [RequireSiteRole(SiteRole.Editor)]
    public Task<IReadOnlyList<MemberDto>> GetMembers(Guid siteId, CancellationToken ct)
        => mediator.Send(new GetMembersQuery(siteId), ct);

    /// <summary>Gives an existing account access to the site.</summary>
    [HttpPost("sites/{siteId:guid}/members")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult> AddMember(Guid siteId, MemberAddDto member, CancellationToken ct)
        => ToResponse(await mediator.Send(new AddMemberCommand(siteId, member.Email, member.Role!.Value), ct));

    [HttpPut("sites/{siteId:guid}/members/{userId:guid}")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult> ChangeRole(Guid siteId, Guid userId, MemberRoleDto member, CancellationToken ct)
        => ToResponse(await mediator.Send(new ChangeMemberRoleCommand(siteId, userId, member.Role!.Value), ct));

    [HttpDelete("sites/{siteId:guid}/members/{userId:guid}")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult> RemoveMember(Guid siteId, Guid userId, CancellationToken ct)
        => ToResponse(await mediator.Send(new RemoveMemberCommand(siteId, userId), ct));

    private ActionResult ToResponse(ServiceResult result)
        => result.IsSuccess ? NoContent() : Failure(result.Error, result.Message);

    private ObjectResult Failure(ServiceError error, string message) => Problem(
        detail: message,
        statusCode: error switch
        {
            ServiceError.NotFound => StatusCodes.Status404NotFound,
            ServiceError.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        });
}
