using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.Entities;
using HBlog.Domain.ValueObjects;
using NUnit.Framework;

namespace HBlog.UnitTests.Domain;

public class SlugTests
{
    [TestCase("Hello, World!", "hello-world")]
    [TestCase("  Trip to   Seoul - day 1 ", "trip-to-seoul-day-1")]
    [TestCase("서울 여행", "서울-여행")]
    [TestCase("Café Olé", "café-olé")]
    public void Text_becomes_a_slug(string input, string expected)
    {
        var slug = Slug.FromString(input);

        Assert.That(slug.Value, Is.EqualTo(expected));
        Assert.That(Slug.FromValue(slug.Value), Is.EqualTo(slug));
    }

    [Test]
    public void Long_text_is_cut_to_a_valid_slug()
    {
        var slug = Slug.FromString(new string('a', Slug.MaxLength - 1) + " bbb");

        Assert.That(slug.Value, Is.EqualTo(new string('a', Slug.MaxLength - 1)));
    }

    [TestCase("🎉🎉")]
    [TestCase("!!!")]
    [TestCase(" ")]
    public void Text_without_letters_or_numbers_is_rejected(string input)
        => Assert.Throws<DomainException>(() => Slug.FromString(input));

    [TestCase("Upper")]
    [TestCase("two--hyphens")]
    [TestCase("with space")]
    [TestCase("newline\n")]
    [TestCase("a/b")]
    public void Malformed_slugs_are_rejected(string value)
        => Assert.Throws<DomainException>(() => Slug.FromValue(value));

    [TestCase("#travel", "travel", "travel")]
    [TestCase("C", "C", "c")]
    [TestCase("C#", "C#", "csharp")]
    [TestCase("C++", "C++", "cplusplus")]
    public void Tags_drop_the_hashtag_and_stay_distinct(string input, string name, string slug)
    {
        var tag = Tag.Create(Guid.NewGuid(), input);

        Assert.That((tag.Name, tag.Slug.Value), Is.EqualTo((name, slug)));
    }
}
