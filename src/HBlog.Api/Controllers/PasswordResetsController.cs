using HBlog.Contract.DTOs;
using HBlog.Infrastructure.Authentications;
using HBlog.Infrastructure.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HBlog.Api.Controllers;

public class PasswordResetsController(PasswordResets resets) : BaseApiController
{
    /// <summary>
    /// Creates a link for someone who is locked out. Only for administrators: a site owner could
    /// otherwise take over a member's account, along with that person's own sites.
    /// </summary>
    [HttpPost("admin/password-resets")]
    [Authorize(Policy = HBlogPolicy.RequireAdminRole)]
    public async Task<ActionResult<PasswordResetCreatedDto>> Create(PasswordResetCreateDto reset, CancellationToken ct)
        => ToResponse(await resets.CreateAsync(reset.Account, User.GetUserId(), ct));

    /// <summary>Says whose password a link changes.</summary>
    [HttpPost("password-resets/check")]
    public async Task<ActionResult<PasswordResetAccountDto>> Check(PasswordResetTokenDto reset, CancellationToken ct)
        => ToResponse(await resets.CheckAsync(reset.Token, ct));

    /// <summary>Sets the new password and signs the account out everywhere.</summary>
    [HttpPost("password-resets/use")]
    public async Task<ActionResult> Use(PasswordResetUseDto reset, CancellationToken ct)
        => ToResponse(await resets.UseAsync(reset.Token, reset.Password, ct));
}
