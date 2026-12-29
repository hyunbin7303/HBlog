using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using HBlog.Domain.ValueObjects;
using MediatR;

namespace HBlog.Application.Commands.Entries;

public record UpdateEntryCommand(Guid SiteId, Guid EntryId, EntrySaveDto Entry) : IRequest<ServiceResult<EntryDto>>;

public class UpdateEntryCommandHandler(IEntryRepository entries, IMediaRepository media, IMediaStorage storage) : IRequestHandler<UpdateEntryCommand, ServiceResult<EntryDto>>
{
    public async Task<ServiceResult<EntryDto>> Handle(UpdateEntryCommand request, CancellationToken ct)
    {
        var entry = await entries.GetAsync(request.SiteId, request.EntryId, ct);
        if (entry is null)
            return ServiceResult.Fail<EntryDto>(ServiceError.NotFound, "Entry not found.");

        // The slug never follows the title, because that would break links people already shared.
        var slug = string.IsNullOrWhiteSpace(request.Entry.Slug) ? entry.Slug : Slug.FromValue(request.Entry.Slug);
        entry.Update(slug, await entries.BuildAsync(media, request.SiteId, request.Entry, ct));

        return await entries.TrySaveAsync(ct)
            ? ServiceResult.Success(entry.ToDto(storage))
            : ServiceResult.Fail<EntryDto>(ServiceError.Conflict, EntryContentBuilder.ConflictMessage);
    }
}
