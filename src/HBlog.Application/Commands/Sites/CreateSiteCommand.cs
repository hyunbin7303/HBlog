using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Sites;

public record CreateSiteCommand(Guid UserId, SiteSaveDto Site) : IRequest<ServiceResult<SiteDto>>;

public class CreateSiteCommandHandler(ISiteRepository sites, IUserRepository users)
    : IRequestHandler<CreateSiteCommand, ServiceResult<SiteDto>>
{
    public async Task<ServiceResult<SiteDto>> Handle(CreateSiteCommand request, CancellationToken ct)
    {
        // A deleted account's token stays valid until it expires.
        var user = await users.GetUserByIdAsync(request.UserId);
        if (user is null || user.IsDeleted)
            return ServiceResult.Fail<SiteDto>(ServiceError.NotFound, "Account not found.");

        var site = Site.Create(request.Site.Name, request.Site.Slug, user.Id);
        sites.Add(site);

        return await sites.TrySaveAsync(ct)
            ? ServiceResult.Success(site.ToDto(SiteRole.Owner))
            : ServiceResult.Fail<SiteDto>(ServiceError.Conflict, "That slug is already in use.");
    }
}
