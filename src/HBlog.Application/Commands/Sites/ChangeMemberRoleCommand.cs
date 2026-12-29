using HBlog.Contract.Common;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Sites;

public record ChangeMemberRoleCommand(Guid SiteId, Guid UserId, SiteRole Role) : IRequest<ServiceResult>;

public class ChangeMemberRoleCommandHandler(ISiteRepository sites) : IRequestHandler<ChangeMemberRoleCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(ChangeMemberRoleCommand request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        if (site is null || !site.ChangeRole(request.UserId, request.Role))
            return ServiceResult.Fail(ServiceError.NotFound, "Member not found.");

        await sites.TrySaveAsync(ct);
        return ServiceResult.Success();
    }
}
