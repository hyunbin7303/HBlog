using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Sites;

public record CreateInviteCommand(Guid SiteId, InviteCreateDto Invite) : IRequest<ServiceResult<InviteCreatedDto>>;

public class CreateInviteCommandHandler(IInviteRepository invites) : IRequestHandler<CreateInviteCommand, ServiceResult<InviteCreatedDto>>
{
    public async Task<ServiceResult<InviteCreatedDto>> Handle(CreateInviteCommand request, CancellationToken ct)
    {
        if ((await invites.ListOpenAsync(request.SiteId, ct)).Count >= Invite.MaxOpenPerSite)
            return ServiceResult.Fail<InviteCreatedDto>(ServiceError.Conflict, $"A site can have up to {Invite.MaxOpenPerSite} open invites. Cancel one first.");

        var (invite, token) = Invite.Create(request.SiteId, request.Invite.Name, request.Invite.Role);
        await invites.AddAsync(invite, ct);
        return ServiceResult.Success(new InviteCreatedDto(invite.ToDto(), token));
    }
}

public record CancelInviteCommand(Guid SiteId, Guid InviteId) : IRequest<ServiceResult>;

public class CancelInviteCommandHandler(IInviteRepository invites) : IRequestHandler<CancelInviteCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(CancelInviteCommand request, CancellationToken ct)
        => await invites.CancelAsync(request.SiteId, request.InviteId, ct)
            ? ServiceResult.Success()
            : ServiceResult.Fail(ServiceError.NotFound, "Invite not found. It may have been used already.");
}
