using System.Text;
using System.Text.RegularExpressions;
using HBlog.Domain.Common;
using HBlog.Domain.Common.Exceptions;

namespace HBlog.Domain.ValueObjects;

/// <summary>URL-friendly name. Letters from any alphabet are allowed, so titles do not have to be in English.</summary>
public sealed partial class Slug : IEquatable<Slug>
{
    public string Value { get; }
    public const int MaxLength = 200;

    private Slug(string value)
    {
        Value = value;
    }

    public static Slug FromString(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new DomainException("Cannot create slug from empty string");

        var slug = GenerateSlug(input);
        
        if (slug.Length > MaxLength)
            slug = slug[..MaxLength].Trim('-');

        if (slug.Length == 0)
            throw new DomainException("Cannot create a slug without any letters or numbers");

        return new Slug(slug);
    }

    public static Slug FromValue(string slugValue)
    {
        if (string.IsNullOrWhiteSpace(slugValue))
            throw new DomainException("Slug cannot be empty");
            
        if (!IsValidSlug(slugValue))
            throw new DomainException("Invalid slug format. Use lowercase letters, numbers, and hyphens only, up to 200 characters");

        return new Slug(slugValue);
    }

    private static string GenerateSlug(string input)
    {
        var slug = input.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        slug = SlugRegex().Replace(slug, "");
        slug = WhitespaceRegex().Replace(slug, "-");
        slug = slug.Trim('-');
        return slug;
    }

    private static bool IsValidSlug(string value)
    {
        return value.Length <= MaxLength
            && value.IsNormalized(NormalizationForm.FormC)
            && value == value.ToLowerInvariant()
            && ValidSlugRegex().IsMatch(value);
    }

    [GeneratedRegex(@"[^\p{L}\p{M}\p{N}\s-]")]
    private static partial Regex SlugRegex();
    
    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex WhitespaceRegex();
    
    [GeneratedRegex(@"\A[\p{L}\p{M}\p{N}]+(?:-[\p{L}\p{M}\p{N}]+)*\z")]
    private static partial Regex ValidSlugRegex();

    public bool Equals(Slug? other)
    {
        if (other is null) return false;
        return string.Equals(Value, other.Value, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => obj is Slug other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();
    public static implicit operator string(Slug slug) => slug.Value;
    public override string ToString() => Value;
}