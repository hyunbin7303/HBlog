using HBlog.Application.Media;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Entries;

public record GetEntriesQuery(Guid SiteId, EntryListQuery Query) : IRequest<PagedDto<EntrySummaryDto>>;

public class GetEntriesQueryHandler(IEntryReader reader) : IRequestHandler<GetEntriesQuery, PagedDto<EntrySummaryDto>>
{
    public Task<PagedDto<EntrySummaryDto>> Handle(GetEntriesQuery request, CancellationToken ct)
        => reader.ListAsync(request.SiteId, request.Query, ct);
}

public record GetEntryQuery(Guid SiteId, Guid EntryId) : IRequest<ServiceResult<EntryDto>>;

public class GetEntryQueryHandler(IEntryRepository entries, IMediaStorage storage) : IRequestHandler<GetEntryQuery, ServiceResult<EntryDto>>
{
    public async Task<ServiceResult<EntryDto>> Handle(GetEntryQuery request, CancellationToken ct)
        => await entries.GetAsync(request.SiteId, request.EntryId, ct) is { } entry
            ? ServiceResult.Success(entry.ToDto(storage))
            : ServiceResult.Fail<EntryDto>(ServiceError.NotFound, "Entry not found.");
}

public record GetTagsQuery(Guid SiteId) : IRequest<IReadOnlyList<TagDto>>;

public class GetTagsQueryHandler(IEntryReader reader) : IRequestHandler<GetTagsQuery, IReadOnlyList<TagDto>>
{
    public Task<IReadOnlyList<TagDto>> Handle(GetTagsQuery request, CancellationToken ct)
        => reader.ListTagsAsync(request.SiteId, ct);
}
