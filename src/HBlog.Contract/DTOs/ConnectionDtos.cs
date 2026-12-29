#nullable enable
using System.ComponentModel.DataAnnotations;
using HBlog.Domain.Entities;

namespace HBlog.Contract.DTOs;

public record ApiKeyDto(Guid Id, string Name, string Value, DateTime CreatedAt, DateTime? LastUsedAt);

/// <summary>What a frontend needs to show the site's content.</summary>
/// <param name="AllowedOrigins">Websites that may use the keys from a browser. Empty means any.</param>
public record ConnectionDto(IReadOnlyList<ApiKeyDto> Keys, IReadOnlyList<string> AllowedOrigins);

public record ApiKeyCreateDto([Required, StringLength(ApiKey.NameMaxLength)] string Name);

public record AllowedOriginsDto([Required] List<string> Origins);
