using HtmlAgilityPack;

namespace Apps.Storyblok.Extensions;

public static class HtmlAgilityPackExtensions
{
    public static HtmlNode? GetNextSpan(this HtmlNode node, List<HtmlNode> spans)
    {
        for (var sibling = node.NextSibling; sibling != null; sibling = sibling.NextSibling)
        {
            if (spans.Contains(sibling))
                return sibling;
        }

        return null;
    }

    public static bool NeedsSeparator(this HtmlNode previousSpan, HtmlNode? nextSpan)
    {
        return nextSpan != null &&
               !char.IsWhiteSpace(previousSpan.InnerText.LastOrDefault()) &&
               !char.IsWhiteSpace(nextSpan.InnerText.FirstOrDefault());
    }
}