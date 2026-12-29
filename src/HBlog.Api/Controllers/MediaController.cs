using System.ComponentModel.DataAnnotations;
using HBlog.Api.Authorization;
using HBlog.Application.Commands.Media;
using HBlog.Application.Queries.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HBlog.Api.Controllers;

public class MediaUploadForm
{
    /// <summary>A JPEG, PNG, WebP or HEIC photo of up to 25 MB.</summary>
    [Required]
    public IFormFile File { get; set; } = null!;

    [StringLength(MediaFile.AltMaxLength)]
    public string? Alt { get; set; }
}

/// <summary>A site's photo library.</summary>
[Authorize]
public class MediaController(IMediator mediator) : BaseApiController
{
    private const int MaxFileBytes = 25 * 1024 * 1024;

    /// <summary>Lists photos, newest first.</summary>
    [HttpGet("sites/{siteId:guid}/media")]
    [RequireSiteRole(SiteRole.Editor)]
    public Task<PagedDto<MediaDto>> List(Guid siteId, [FromQuery] PageQuery page, CancellationToken ct)
        => mediator.Send(new GetMediaQuery(siteId, page), ct);

    /// <summary>Uploads one photo. Location and camera details are removed.</summary>
    [HttpPost("sites/{siteId:guid}/media")]
    [RequireSiteRole(SiteRole.Editor)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileBytes + 64 * 1024)]
    public async Task<ActionResult<MediaDto>> Upload(Guid siteId, [FromForm] MediaUploadForm form, CancellationToken ct)
    {
        if (form.File.Length > MaxFileBytes)
            return Failure(ServiceError.Invalid, "Photos can be up to 25 MB.");

        var content = new byte[form.File.Length];
        await using (var stream = form.File.OpenReadStream())
            await stream.ReadExactlyAsync(content, ct);

        return ToResponse(await mediator.Send(new UploadMediaCommand(siteId, form.File.FileName, form.Alt, content), ct));
    }

    /// <summary>Changes a photo's alt text.</summary>
    [HttpPut("sites/{siteId:guid}/media/{mediaId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult<MediaDto>> Update(Guid siteId, Guid mediaId, MediaUpdateDto media, CancellationToken ct)
        => ToResponse(await mediator.Send(new UpdateMediaCommand(siteId, mediaId, media.Alt), ct));

    /// <summary>Deletes a photo that no entry uses.</summary>
    [HttpDelete("sites/{siteId:guid}/media/{mediaId:guid}")]
    [RequireSiteRole(SiteRole.Editor)]
    public async Task<ActionResult> Delete(Guid siteId, Guid mediaId, CancellationToken ct)
        => ToResponse(await mediator.Send(new DeleteMediaCommand(siteId, mediaId), ct));
}
