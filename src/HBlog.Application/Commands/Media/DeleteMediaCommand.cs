using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Media;

public record DeleteMediaCommand(Guid SiteId, Guid MediaId) : IRequest<ServiceResult>;

public class DeleteMediaCommandHandler(IMediaRepository media, IMediaStorage storage) : IRequestHandler<DeleteMediaCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(DeleteMediaCommand request, CancellationToken ct)
    {
        var file = await media.GetAsync(request.SiteId, request.MediaId, ct);
        if (file is null)
            return ServiceResult.Fail(ServiceError.NotFound, "Photo not found.");

        var usedIn = await media.GetUsedInAsync(request.SiteId, request.MediaId, ct);
        if (usedIn.Count > 0)
            return ServiceResult.Fail(ServiceError.Conflict, $"This photo is still used in: {string.Join(", ", usedIn)}.");

        media.Remove(file);
        await media.SaveAsync(ct);
        await storage.DeleteAsync(file.Sizes.Select(file.KeyFor).ToList());
        return ServiceResult.Success();
    }
}
