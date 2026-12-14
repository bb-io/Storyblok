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
    public void ToJson_SeveralNodesBeforeFirstSpan_KeepTheirOrder()
    {
        // Arrange
        string html = $"<html><body><div {ConverterConstants.TextGroupAttr}=\"g\">" + 
                      $"Hello <b>dear </b><span id=\"{GetKey(0)}\">world</span>" +
                      $"</div></body></html>";

        // Act
        var result = JsonConvert.DeserializeObject<Dictionary<string, string>>(StoryblokToJsonConverter.ToJson(html, "2"))!;

        // Assert
        Assert.AreEqual("Hello <b>dear </b>world", result[GetKey(0)]);
    }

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
        string json = StoryblokToJsonConverter.ToJson(translatedHtml, "2");
        var result = JsonConvert.DeserializeObject<Dictionary<string, string>>(json)!;

        // Assert
        Assert.AreEqual("Geh zum Smallpdf ", result[GetKey(0)]);
        Assert.AreEqual("PDF in Excel", result[GetKey(1)]);
        Assert.AreEqual(" Tool.", result[GetKey(2)]);
    }

    private static string ExportHtml()
    {
        var html = StoryblokToHtmlConverter.ToHtml(JsonConvert.SerializeObject(Export), "1", "2");
        return Encoding.UTF8.GetString(html);
    }

    private static string GetKey(int node)
    {
        return
            $"{Uid}:ArticleRichText:@richtext:richtext/content[2:ordered_list]" +
            $".content[0:list_item].content[0:paragraph].content[{node}].text";
    }
}