using System.Text;
using Apps.Storyblok.ContentConverters;
using Apps.Storyblok.ContentConverters.Constants;
using Newtonsoft.Json;
using Storyblok.Base;

namespace Tests.Storyblok.Unit;

[TestClass]
public class SentenceSplitTests
{
    private const string Uid = "11111111-2222-3333-4444-555555555555";

    private static readonly Dictionary<string, string> Export = new()
    {
        [GetKey(0)] = "Go to the Smallpdf ",
        [GetKey(1)] = "PDF to Excel", // link
        [GetKey(2)] = " tool.",
        [$"{Uid}:ArticleHowToStep:text"] = "Drag and drop your PDF to convert to Excel."
    };

    [TestMethod]
    public async Task ToHtml_SplitSentence_ExportsOneBlockWithInlineSpans()
    {
        // Act
        string html = ExportHtml();
        await new FileManager().UploadAsync(new MemoryStream(Encoding.UTF8.GetBytes(html)), "text/html", "sentence-split.html");

        // Assert
        StringAssert.Contains(html, "data-text-group=");
        StringAssert.Contains(html, ">Go to the Smallpdf </span>");
        StringAssert.Contains(html, ">PDF to Excel</span>");
        StringAssert.Contains(html, "> tool.</span></div>");
        StringAssert.Contains(html, ":ArticleHowToStep:text\">Drag and drop");
    }

    [TestMethod]
    public void ToJson_TranslatedGroup_MapsSpansBackAndKeepsLooseWords()
    {
        // Arrange
        string translatedHtml = ExportHtml()
            .Replace(">Go to the Smallpdf </span>", ">Geh</span> zum Smallpdf ")
            .Replace(">PDF to Excel</span>", ">PDF in Excel</span>")
            .Replace("> tool.</span>", "> Tool.</span>");

        // Act
        var result = Import(translatedHtml);

        // Assert
        Assert.AreEqual("Geh zum Smallpdf ", result[GetKey(0)]);
        Assert.AreEqual("PDF in Excel", result[GetKey(1)]);
        Assert.AreEqual(" Tool.", result[GetKey(2)]);
    }

    [TestMethod]
    public void ToJson_SeveralNodesBeforeFirstSpan_KeepTheirOrder()
    {
        // Arrange
        string html = Group($"Hello <b>dear </b><span id=\"{GetKey(0)}\">world</span>");

        // Act
        var result = Import(html);

        // Assert
        Assert.AreEqual("Hello <b>dear </b>world", result[GetKey(0)]);
    }

    [TestMethod]
    public void ToJson_PunctuationMovedToLastSpan_GetsNoSpaceBefore()
    {
        // Arrange
        string translatedHtml = ExportHtml()
            .Replace(">Go to the Smallpdf </span>", ">Rufe das Smallpdf-Tool </span>")
            .Replace(">PDF to Excel</span>", ">PDF zu Excel auf</span>")
            .Replace("> tool.</span>", ">.</span>");

        // Act
        var result = Import(translatedHtml);

        // Assert
        Assert.AreEqual("Rufe das Smallpdf-Tool PDF zu Excel auf.", JoinSentence(result));
    }

    [TestMethod]
    public void ToJson_OldFileWithSpacingAttributes_IgnoresThem()
    {
        // Arrange
        string html = Group(
            $"<span id=\"{GetKey(0)}\" data-suffix=\" \">Wähle </span>" +
            $"<span id=\"{GetKey(1)}\">Einfügen</span>" +
            $"<span id=\"{GetKey(2)}\" data-prefix=\" \">, wenn du das PDF nur sichtbar benötigst.</span>");

        // Act
        var result = Import(html);

        // Assert
        Assert.AreEqual("Wähle Einfügen, wenn du das PDF nur sichtbar benötigst.", JoinSentence(result));
    }

    [TestMethod]
    public void ToJson_SpaceBetweenSpans_IsKeptOnce()
    {
        // Arrange
        string html = Group($"<span id=\"{GetKey(0)}\">Hallo</span> <span id=\"{GetKey(1)}\">Welt</span>");

        // Act
        var result = Import(html);

        // Assert
        Assert.AreEqual("Hallo ", result[GetKey(0)]);
        Assert.AreEqual("Welt", result[GetKey(1)]);
    }

    [TestMethod]
    public void ToJson_WordsMovedIntoWhitespaceOnlySpan_AreKept()
    {
        // Arrange
        string html = Group(
            $"<span id=\"{GetKey(0)}\">Geh</span>" +
            $"<span id=\"{GetKey(1)}\" data-whitespace-only=\"true\"> </span>zum " +
            $"<span id=\"{GetKey(2)}\">Smallpdf Tool</span>");

        // Act
        var result = Import(html);

        // Assert
        Assert.AreEqual(" zum ", result[GetKey(1)]);
    }
    
    [DataTestMethod]
    [DataRow("\t", "\t")]
    [DataRow("", " ")]
    public void ToJson_WhitespaceOnlySpan_KeepsExactWhitespace(string translated, string expected)
    {
        // Arrange
        string html = Group(
            $"<span id=\"{GetKey(0)}\">Geh</span>" +
            $"<span id=\"{GetKey(1)}\" data-whitespace-only=\"true\">{translated}</span>" +
            $"<span id=\"{GetKey(2)}\">zum Tool</span>");

        // Act
        var result = Import(html);

        // Assert
        Assert.AreEqual(expected, result[GetKey(1)]);
    }

    private static string ExportHtml()
    {
        var html = StoryblokToHtmlConverter.ToHtml(JsonConvert.SerializeObject(Export), "1", "2");
        return Encoding.UTF8.GetString(html);
    }

    private static string Group(string innerHtml)
    {
        return $"<html><body><div {ConverterConstants.TextGroupAttr}=\"g\">{innerHtml}</div></body></html>";
    }

    private static Dictionary<string, string> Import(string html)
    {
        return JsonConvert.DeserializeObject<Dictionary<string, string>>(StoryblokToJsonConverter.ToJson(html, "2"))!;
    }

    private static string JoinSentence(Dictionary<string, string> result)
    {
        return string.Concat(result[GetKey(0)], result[GetKey(1)], result[GetKey(2)]);
    }

    private static string GetKey(int node)
    {
        return
            $"{Uid}:ArticleRichText:@richtext:richtext/content[2:ordered_list]" +
            $".content[0:list_item].content[0:paragraph].content[{node}].text";
    }
}