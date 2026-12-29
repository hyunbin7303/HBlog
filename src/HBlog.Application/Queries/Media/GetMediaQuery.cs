using HBlog.Application.Media;
using HBlog.Contract.DTOs;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Queries.Media;

public record GetMediaQuery(Guid SiteId, PageQuery Page) : IRequest<PagedDto<MediaDto>>;

public class GetMediaQueryHandler(IMediaRepository media, IMediaStorage storage) : IRequestHandler<GetMediaQuery, PagedDto<MediaDto>>
{
    public async Task<PagedDto<MediaDto>> Handle(GetMediaQuery request, CancellationToken ct)
    {
        var (page, pageSize) = (request.Page.Page, request.Page.PageSize);
        var (items, total) = await media.ListAsync(request.SiteId, page, pageSize, ct);
        return new PagedDto<MediaDto>(items.ConvertAll(m => m.ToDto(storage)), total, page, pageSize);
    }
}
