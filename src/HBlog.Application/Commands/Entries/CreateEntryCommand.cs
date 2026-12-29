using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using HBlog.Domain.ValueObjects;
using MediatR;

namespace HBlog.Application.Commands.Entries;

public record CreateEntryCommand(Guid SiteId, Guid UserId, EntryCreateDto Entry) : IRequest<ServiceResult<EntryDto>>;

public class CreateEntryCommandHandler(IEntryRepository entries, IUserRepository users, IMediaRepository media, IMediaStorage storage)
    : IRequestHandler<CreateEntryCommand, ServiceResult<EntryDto>>
{
    public async Task<ServiceResult<EntryDto>> Handle(CreateEntryCommand request, CancellationToken ct)
    {
        var (siteId, type) = (request.SiteId, request.Entry.Type!.Value);

        // Loaded first so the new entry's Author is filled in for the response.
        await users.GetUserByIdAsync(request.UserId);
        var content = await entries.BuildAsync(media, siteId, request.Entry, ct);
        var slug = string.IsNullOrWhiteSpace(request.Entry.Slug)
            ? await entries.FreeSlugAsync(siteId, type, request.Entry.Title, ct)
            : Slug.FromValue(request.Entry.Slug);

        var entry = Entry.Create(siteId, request.UserId, type, slug, content);
        entries.Add(entry);

        return await entries.TrySaveAsync(ct)
            ? ServiceResult.Success(entry.ToDto(storage))
            : ServiceResult.Fail<EntryDto>(ServiceError.Conflict, EntryContentBuilder.ConflictMessage);
    }
}
