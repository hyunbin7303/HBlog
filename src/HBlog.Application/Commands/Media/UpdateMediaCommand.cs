using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Media;

public record UpdateMediaCommand(Guid SiteId, Guid MediaId, string Alt) : IRequest<ServiceResult<MediaDto>>;

public class UpdateMediaCommandHandler(IMediaRepository media, IMediaStorage storage)
    : IRequestHandler<UpdateMediaCommand, ServiceResult<MediaDto>>
{
    public async Task<ServiceResult<MediaDto>> Handle(UpdateMediaCommand request, CancellationToken ct)
    {
        var file = await media.GetAsync(request.SiteId, request.MediaId, ct);
        if (file is null)
            return ServiceResult.Fail<MediaDto>(ServiceError.NotFound, "Photo not found.");

        file.SetAlt(request.Alt);
        await media.SaveAsync(ct);
        return ServiceResult.Success(file.ToDto(storage));
    }
}
