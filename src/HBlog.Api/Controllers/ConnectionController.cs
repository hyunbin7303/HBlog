using HBlog.Api.Authorization;
using HBlog.Application.Commands.Connection;
using HBlog.Application.Queries.Sites;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HBlog.Api.Controllers;

/// <summary>Connecting a site to the frontend that shows it.</summary>
[Authorize]
public class ConnectionController(IMediator mediator) : BaseApiController
{
    [HttpGet("sites/{siteId:guid}/connection")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<ConnectionDto>> Get(Guid siteId, CancellationToken ct)
        => ToResponse(await mediator.Send(new GetConnectionQuery(siteId), ct));

    [HttpPost("sites/{siteId:guid}/keys")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult<ApiKeyDto>> CreateKey(Guid siteId, ApiKeyCreateDto key, CancellationToken ct)
        => ToResponse(await mediator.Send(new CreateApiKeyCommand(siteId, key.Name), ct));

    /// <summary>Deletes a key. Websites that use it stop working.</summary>
    [HttpDelete("sites/{siteId:guid}/keys/{keyId:guid}")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult> DeleteKey(Guid siteId, Guid keyId, CancellationToken ct)
        => ToResponse(await mediator.Send(new DeleteApiKeyCommand(siteId, keyId), ct));

    /// <summary>Replaces the list of websites that may use the keys. An empty list allows any.</summary>
    [HttpPut("sites/{siteId:guid}/allowed-origins")]
    [RequireSiteRole(SiteRole.Owner)]
    public async Task<ActionResult<AllowedOriginsDto>> SetAllowedOrigins(Guid siteId, AllowedOriginsDto allowed, CancellationToken ct)
        => ToResponse(await mediator.Send(new SetAllowedOriginsCommand(siteId, allowed.Origins), ct));
}
