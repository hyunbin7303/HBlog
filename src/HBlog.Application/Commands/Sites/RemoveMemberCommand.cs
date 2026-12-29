using HBlog.Contract.Common;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Sites;

public record RemoveMemberCommand(Guid SiteId, Guid UserId) : IRequest<ServiceResult>;

public class RemoveMemberCommandHandler(ISiteRepository sites) : IRequestHandler<RemoveMemberCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(RemoveMemberCommand request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        if (site is null || !site.RemoveMember(request.UserId))
            return ServiceResult.Fail(ServiceError.NotFound, "Member not found.");

        await sites.TrySaveAsync(ct);
        return ServiceResult.Success();
    }
}
