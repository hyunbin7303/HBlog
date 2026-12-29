#nullable enable
using AngleSharp.Html.Dom;
using Ganss.Xss;
using Markdig;

namespace HBlog.Infrastructure.Content;

/// <summary>
/// Turns Markdown into HTML that is safe to put on someone's website. Markdown may contain
/// any HTML, so the result is reduced to a list of harmless tags and attributes.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables().UseTaskLists().UseEmphasisExtras().UseAutoLinks().Build();

    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    public static string ToHtml(string markdown) => Sanitizer.Sanitize(Markdown.ToHtml(markdown, Pipeline)).Trim();

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer(new HtmlSanitizerOptions
        {
            AllowedTags = Set(
                "p br hr h1 h2 h3 h4 h5 h6 strong em b i u s del ins mark small sub sup blockquote q cite code pre kbd samp " +
                "ul ol li dl dt dd table caption thead tbody tfoot tr th td a img figure figcaption div span details summary input"),
            AllowedAttributes = Set("href src alt title width height align colspan rowspan start type checked disabled open class"),
            UriAttributes = Set("href src"),
            AllowedSchemes = Set("http https mailto tel"),
        });
        sanitizer.PostProcessNode += (_, e) =>
        {
            // Only the boxes of task lists, never fields that could ask a visitor for something.
            if (e.Node is IHtmlInputElement input && input.GetAttribute("type") != "checkbox")
                input.Remove();
            // Classes would pick up the website's own styles. Languages of code blocks are useful.
            else if (e.Node is IHtmlElement element && element.HasAttribute("class")
                     && !(element.LocalName == "code" && element.ClassName!.StartsWith("language-", StringComparison.Ordinal)))
                element.RemoveAttribute("class");
        };
        return sanitizer;
    }

    private static HashSet<string> Set(string names) => new(names.Split(' '), StringComparer.OrdinalIgnoreCase);
}
