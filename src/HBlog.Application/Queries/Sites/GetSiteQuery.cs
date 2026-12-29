using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Sites;

public record GetSiteQuery(Guid SiteId, Guid UserId) : IRequest<ServiceResult<SiteDto>>;

public class GetSiteQueryHandler(ISiteRepository sites) : IRequestHandler<GetSiteQuery, ServiceResult<SiteDto>>
{
    public async Task<ServiceResult<SiteDto>> Handle(GetSiteQuery request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        var member = site?.Memberships.SingleOrDefault(m => m.UserId == request.UserId);

        return member is null
            ? ServiceResult.Fail<SiteDto>(ServiceError.NotFound, "Site not found.")
            : ServiceResult.Success(site.ToDto(member.Role));
    }
}
