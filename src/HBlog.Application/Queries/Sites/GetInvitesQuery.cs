using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Sites;

public record GetInvitesQuery(Guid SiteId) : IRequest<IReadOnlyList<InviteDto>>;

public class GetInvitesQueryHandler(IInviteRepository invites) : IRequestHandler<GetInvitesQuery, IReadOnlyList<InviteDto>>
{
    public async Task<IReadOnlyList<InviteDto>> Handle(GetInvitesQuery request, CancellationToken ct)
        => (await invites.ListOpenAsync(request.SiteId, ct)).ConvertAll(i => i.ToDto());
}
