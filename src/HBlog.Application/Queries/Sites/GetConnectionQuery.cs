using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Sites;

public record GetConnectionQuery(Guid SiteId) : IRequest<ServiceResult<ConnectionDto>>;

public class GetConnectionQueryHandler(ISiteRepository sites, IApiKeyRepository keys) : IRequestHandler<GetConnectionQuery, ServiceResult<ConnectionDto>>
{
    public async Task<ServiceResult<ConnectionDto>> Handle(GetConnectionQuery request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        if (site is null)
            return ServiceResult.Fail<ConnectionDto>(ServiceError.NotFound, "Site not found.");

        var all = await keys.ListAsync(request.SiteId, ct);
        return ServiceResult.Success(new ConnectionDto(all.ConvertAll(k => k.ToDto()), site.AllowedOrigins));
    }
}
