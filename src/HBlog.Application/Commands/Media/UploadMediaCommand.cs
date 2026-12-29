using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Media;

public record UploadMediaCommand(Guid SiteId, string FileName, string Alt, byte[] Content) : IRequest<ServiceResult<MediaDto>>;

public class UploadMediaCommandHandler(IMediaRepository media, IMediaStorage storage, IImageProcessor images)
    : IRequestHandler<UploadMediaCommand, ServiceResult<MediaDto>>
{
    public async Task<ServiceResult<MediaDto>> Handle(UploadMediaCommand request, CancellationToken ct)
    {
        if (!storage.IsConfigured)
            return ServiceResult.Fail<MediaDto>(ServiceError.Unavailable, "Photo storage is not set up on this server.");

        var versions = await images.ProcessAsync(request.Content, ct);
        var file = MediaFile.Create(request.SiteId, request.FileName, request.Alt, versions.Select(v => v.Size));

        // Files go first, so a saved photo always has its files. Clean up if anything fails.
        try
        {
            foreach (var version in versions)
                await storage.PutAsync(file.KeyFor(version.Size), version.Content, "image/webp", ct);

            media.Add(file);
            await media.SaveAsync(ct);
        }
        catch
        {
            await storage.DeleteAsync(file.Sizes.Select(file.KeyFor).ToList());
            throw;
        }
        return ServiceResult.Success(file.ToDto(storage));
    }
}
