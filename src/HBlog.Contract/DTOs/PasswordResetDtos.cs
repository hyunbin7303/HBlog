#nullable enable
using System.ComponentModel.DataAnnotations;

namespace HBlog.Contract.DTOs;

/// <param name="Account">Username or email.</param>
public record PasswordResetCreateDto([Required, StringLength(256)] string Account);

/// <param name="Token">Shown only this once.</param>
public record PasswordResetCreatedDto(string UserName, string? Email, string Token, DateTime ExpiresAt);

public record PasswordResetTokenDto([Required, StringLength(200)] string Token);

public record PasswordResetAccountDto(string UserName);

public record PasswordResetUseDto([Required, StringLength(200)] string Token, [Required, StringLength(20, MinimumLength = 6)] string Password);
