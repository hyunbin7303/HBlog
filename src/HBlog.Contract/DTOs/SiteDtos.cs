using System.ComponentModel.DataAnnotations;
using HBlog.Domain.Entities;

namespace HBlog.Contract.DTOs;

/// <param name="Slug">Lowercase letters, numbers and hyphens. Unique across all sites.</param>
public record SiteSaveDto(
    [Required, StringLength(Site.NameMaxLength)] string Name,
    [Required, StringLength(200)] string Slug);

/// <param name="Role">The signed-in user's role on this site.</param>
public record SiteDto(Guid Id, string Name, string Slug, SiteRole Role, DateTime CreatedAt, DateTime UpdatedAt);

public record MemberDto(Guid UserId, string UserName, string Email, SiteRole Role);

/// <param name="Email">Email of an existing account.</param>
public record MemberAddDto([Required, EmailAddress] string Email, [Required] SiteRole? Role);

public record MemberRoleDto([Required] SiteRole? Role);
