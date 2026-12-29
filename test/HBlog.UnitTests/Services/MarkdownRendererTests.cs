using HBlog.Infrastructure.Content;
using NUnit.Framework;

namespace HBlog.UnitTests.Services;

public class MarkdownRendererTests
{
    [TestCase("## 안녕\n\n**Bold** and ~~gone~~", "<h2>안녕</h2>\n<p><strong>Bold</strong> and <del>gone</del></p>")]
    [TestCase("![A dog](https://media.example.com/a.webp)", "<p><img src=\"https://media.example.com/a.webp\" alt=\"A dog\"></p>")]
    [TestCase("[mail](mailto:a@example.com)", "<p><a href=\"mailto:a@example.com\">mail</a></p>")]
    [TestCase("<p align=\"center\">Hi</p>", "<p align=\"center\">Hi</p>")]
    [TestCase("```js\na < b\n```", "<pre><code class=\"language-js\">a &lt; b\n</code></pre>")]
    [TestCase("", "")]
    public void Renders_what_the_editor_can_write(string markdown, string html) => Assert.That(MarkdownRenderer.ToHtml(markdown), Is.EqualTo(html));

    [Test]
    public void Renders_tables_and_task_lists()
    {
        var html = MarkdownRenderer.ToHtml("| a | b |\n| --- | --- |\n| 1 | 2 |\n\n- [x] done");
        Assert.That(html, Does.Contain("<td>1</td>").And.Contain("type=\"checkbox\"").And.Contain("checked"));
    }

    [TestCase("<script>alert(1)</script>")]
    [TestCase("<img src=x onerror=alert(1)>")]
    [TestCase("[x](javascript:alert(1))")]
    [TestCase("<a href=\"java&#x0A;script:alert(1)\">x</a>")]
    [TestCase("<iframe src=\"https://evil.example\"></iframe>")]
    [TestCase("<svg onload=alert(1)><script>alert(1)</script></svg>")]
    [TestCase("<style>body{display:none}</style><p style=\"position:fixed\">x</p>")]
    [TestCase("<form action=\"https://evil.example\"><input type=\"password\" name=\"p\"><button>Go</button></form>")]
    [TestCase("<div class=\"fixed inset-0\" id=\"root\">x</div>")]
    [TestCase("<math><mtext><table><mglyph><style><img src onerror=alert(1)>")]
    [TestCase("<img src=\"data:text/html,<script>alert(1)</script>\">")]
    public void Drops_anything_that_could_harm_the_website(string markdown)
        => Assert.That(MarkdownRenderer.ToHtml(markdown).ToLowerInvariant(),
            Does.Not.Match("<script|onerror=|onload=|href=\"java|<iframe|<svg|<style|style=|<form|password|<button|class=|id=|data:"));
}
