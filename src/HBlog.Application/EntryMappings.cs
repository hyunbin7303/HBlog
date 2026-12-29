using HBlog.Application.Media;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;

namespace HBlog.Application;

internal static class EntryMappings
{
    public static EntryDto ToDto(this Entry e, IMediaStorage storage) => new(
        e.Id, e.Type, e.Title, e.Slug, e.Excerpt, e.Body, e.Status, e.PublishedAt, e.CreatedAt, e.UpdatedAt,
        e.Author.IsDeleted ? null : e.Author.KnownAs ?? e.Author.UserName,
        e.Items.OrderBy(i => i.Position)
            .Select(i => new EntryItemDto(
                i.Photo?.ToDto(storage),
                i.Video is { } v ? new VideoDto(v.Url, v.Provider, v.EmbedUrl) : null,
                i.Caption)).ToList(),
        e.Tags.OrderBy(t => t.Name).Select(t => new EntryTagDto(t.Name, t.Slug)).ToList());
}
