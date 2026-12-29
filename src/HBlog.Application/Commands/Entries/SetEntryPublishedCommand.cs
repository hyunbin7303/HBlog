using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Entries;

public record SetEntryPublishedCommand(Guid SiteId, Guid EntryId, bool Published) : IRequest<ServiceResult<EntryDto>>;

public class SetEntryPublishedCommandHandler(IEntryRepository entries, IMediaStorage storage) : IRequestHandler<SetEntryPublishedCommand, ServiceResult<EntryDto>>
{
    public async Task<ServiceResult<EntryDto>> Handle(SetEntryPublishedCommand request, CancellationToken ct)
    {
        var entry = await entries.GetAsync(request.SiteId, request.EntryId, ct);
        if (entry is null)
            return ServiceResult.Fail<EntryDto>(ServiceError.NotFound, "Entry not found.");

        if (request.Published) entry.Publish();
        else entry.Unpublish();

        await entries.TrySaveAsync(ct);
        return ServiceResult.Success(entry.ToDto(storage));
    }
}
