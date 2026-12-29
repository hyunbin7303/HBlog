using HBlog.Contract.Common;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Entries;

public record DeleteEntryCommand(Guid SiteId, Guid EntryId) : IRequest<ServiceResult>;

public class DeleteEntryCommandHandler(IEntryRepository entries) : IRequestHandler<DeleteEntryCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(DeleteEntryCommand request, CancellationToken ct)
    {
        var entry = await entries.GetAsync(request.SiteId, request.EntryId, ct);
        if (entry is null)
            return ServiceResult.Fail(ServiceError.NotFound, "Entry not found.");

        entries.Remove(entry);
        await entries.TrySaveAsync(ct);
        return ServiceResult.Success();
    }
}

/// <summary>Removes the tag from the site and from every entry that uses it.</summary>
public record DeleteTagCommand(Guid SiteId, Guid TagId) : IRequest<ServiceResult>;

public class DeleteTagCommandHandler(IEntryRepository entries) : IRequestHandler<DeleteTagCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(DeleteTagCommand request, CancellationToken ct)
    {
        var tag = await entries.GetTagAsync(request.SiteId, request.TagId, ct);
        if (tag is null)
            return ServiceResult.Fail(ServiceError.NotFound, "Tag not found.");

        entries.Remove(tag);
        await entries.TrySaveAsync(ct);
        return ServiceResult.Success();
    }
}
