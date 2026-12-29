using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Sites;

public record GetMySitesQuery(Guid UserId) : IRequest<IReadOnlyList<SiteDto>>;

public class GetMySitesQueryHandler(ISiteRepository sites) : IRequestHandler<GetMySitesQuery, IReadOnlyList<SiteDto>>
{
    public async Task<IReadOnlyList<SiteDto>> Handle(GetMySitesQuery request, CancellationToken ct)
        => (await sites.GetForUserAsync(request.UserId, ct)).ConvertAll(m => m.Site.ToDto(m.Role));
}
