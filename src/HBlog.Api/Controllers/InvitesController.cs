using HBlog.Api.Authorization;
using HBlog.Application.Commands.Sites;
using HBlog.Application.Queries.Sites;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Infrastructure.Authentications;
using HBlog.Infrastructure.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HBlog.Api.Controllers;

/// <summary>Invite links. Without one, nobody can create an account.</summary>
[Authorize]
public class InvitesController(IMediator mediator, InvitedSignUp signUp) : BaseApiController
{
    /// <summary>Lists invites that are not used yet.</summary>
    [HttpGet("sites/{siteId:guid}/invites")]
    [RequireSiteRole(SiteRole.Owner)]
    public Task<IReadOnlyList<InviteDto>> List(Guid siteId, CancellationToken ct) => mediator.Send(new GetInvitesQuery(siteId), ct);

    [HttpPost("sites/{siteId:guid}/invites")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult<InviteCreatedDto>> Create(Guid siteId, InviteCreateDto invite, CancellationToken ct)
        => ToResponse(await mediator.Send(new CreateInviteCommand(siteId, invite), ct));

    [HttpDelete("sites/{siteId:guid}/invites/{inviteId:guid}")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult> Cancel(Guid siteId, Guid inviteId, CancellationToken ct)
        => ToResponse(await mediator.Send(new CancelInviteCommand(siteId, inviteId), ct));

    /// <summary>Says what an invite offers. A POST, so that the token stays out of logs.</summary>
    [HttpPost("invites/check")]
    [AllowAnonymous]
    public async Task<ActionResult<InviteOfferDto>> Check(InviteTokenDto invite, CancellationToken ct)
        => await signUp.CheckAsync(invite.Token, ct) is { } offer ? offer : Failure(ServiceError.NotFound, InvitedSignUp.BadInvite);

    /// <summary>Uses an invite with the account you are signed in to.</summary>
    [HttpPost("invites/accept")]
    public async Task<ActionResult<InviteAcceptedDto>> Accept(InviteTokenDto invite, CancellationToken ct)
        => ToResponse(await signUp.AcceptAsync(User.GetUserId(), invite.Token, ct));
}
