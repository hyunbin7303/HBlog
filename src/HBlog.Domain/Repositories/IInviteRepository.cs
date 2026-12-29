#nullable enable
using HBlog.Domain.Entities;

namespace HBlog.Domain.Repositories;

/// <summary>An open invite is one that is neither used nor expired.</summary>
public interface IInviteRepository
{
    Task<List<Invite>> ListOpenAsync(Guid siteId, CancellationToken ct);
    Task AddAsync(Invite invite, CancellationToken ct);
    /// <returns>False when the site has no such open invite.</returns>
    Task<bool> CancelAsync(Guid siteId, Guid inviteId, CancellationToken ct);
    Task<Invite?> FindOpenAsync(string token, CancellationToken ct);
    /// <summary>Marks an invite as used. Of several attempts at the same moment, only one succeeds.</summary>
    Task<bool> TryUseAsync(Guid inviteId, CancellationToken ct);
}
