using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Sites;

public record GetMembersQuery(Guid SiteId) : IRequest<IReadOnlyList<MemberDto>>;

public class GetMembersQueryHandler(ISiteRepository sites) : IRequestHandler<GetMembersQuery, IReadOnlyList<MemberDto>>
{
    public async Task<IReadOnlyList<MemberDto>> Handle(GetMembersQuery request, CancellationToken ct)
        => (await sites.GetMembersAsync(request.SiteId, ct))
            .ConvertAll(m => new MemberDto(m.UserId, m.User.UserName, m.User.Email, m.Role));
}
