using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Sites;

public record UpdateSiteCommand(Guid SiteId, SiteSaveDto Site) : IRequest<ServiceResult>;

public class UpdateSiteCommandHandler(ISiteRepository sites) : IRequestHandler<UpdateSiteCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(UpdateSiteCommand request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        if (site is null)
            return ServiceResult.Fail(ServiceError.NotFound, "Site not found.");

        site.Update(request.Site.Name, request.Site.Slug);

        return await sites.TrySaveAsync(ct)
            ? ServiceResult.Success()
            : ServiceResult.Fail(ServiceError.Conflict, "That slug is already in use.");
    }
}
