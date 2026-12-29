using HBlog.Domain.Common.Exceptions;
using HBlog.Domain.ValueObjects;
using NUnit.Framework;

namespace HBlog.UnitTests.Domain;

public class WebOriginTests
{
    [TestCase("example.com", "https://example.com")]
    [TestCase(" https://WWW.Example.com/blog?x=1#y ", "https://www.example.com")]
    [TestCase("http://example.com:80", "http://example.com")]
    [TestCase("https://example.com:8443/", "https://example.com:8443")]
    [TestCase("localhost:3000", "https://localhost:3000")]
    [TestCase("http://localhost:3000", "http://localhost:3000")]
    [TestCase("https://한국.com", "https://xn--3e0b707e.com")]
    public void Reads_what_people_paste(string input, string expected) => Assert.That(WebOrigin.Parse(input), Is.EqualTo(expected));

    [TestCase("*")]
    [TestCase("null")]
    [TestCase("example")]
    [TestCase("ftp://example.com")]
    [TestCase("javascript:alert(1)")]
    [TestCase("https://user:pass@example.com")]
    [TestCase("https://*.example.com")]
    [TestCase("two words.com")]
    public void Refuses_anything_else(string input) => Assert.Throws<DomainException>(() => WebOrigin.Parse(input));

    [TestCase("http://localhost:5173", true)]
    [TestCase("http://127.0.0.1:3000", true)]
    [TestCase("https://localhost.evil.com", false)]
    [TestCase("null", false)]
    public void Knows_local_addresses(string origin, bool local) => Assert.That(WebOrigin.IsLocal(origin), Is.EqualTo(local));
}
