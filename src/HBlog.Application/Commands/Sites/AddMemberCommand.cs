using HBlog.Contract.Common;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Sites;

public record AddMemberCommand(Guid SiteId, string Email, SiteRole Role) : IRequest<ServiceResult>;

public class AddMemberCommandHandler(ISiteRepository sites, IUserRepository users)
    : IRequestHandler<AddMemberCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(AddMemberCommand request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        if (site is null)
            return ServiceResult.Fail(ServiceError.NotFound, "Site not found.");

        var user = await users.GetUserByEmailAsync(request.Email);
        if (user is null || user.IsDeleted)
            return ServiceResult.Fail(ServiceError.NotFound, "No account uses that email. Send them an invite link instead.");

        site.AddMember(user.Id, request.Role);

        return await sites.TrySaveAsync(ct)
            ? ServiceResult.Success()
            : ServiceResult.Fail(ServiceError.Conflict, "User is already a member of this site.");
    }
}
