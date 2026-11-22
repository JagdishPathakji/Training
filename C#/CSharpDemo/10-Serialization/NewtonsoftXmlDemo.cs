using System.Xml;
using Newtonsoft.Json;

namespace CSharpDemo.Serialization;

/// <summary>Demonstrates Newtonsoft.Json conversion between annotated objects and XML.</summary>
public static class NewtonsoftXmlDemo
{
    public static void Run()
    {
        string filePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "newtonsoft-knowledge-base-article.xml");
        JsonSerializerSettings settings = NewtonsoftArticleSample.CreateSettings();

        try
        {
            string json = JsonConvert.SerializeObject(
                NewtonsoftArticleSample.Create(),
                Newtonsoft.Json.Formatting.None,
                settings);

            XmlDocument xmlDocument =
                JsonConvert.DeserializeXmlNode(
                    json,
                    "article",
                    writeArrayAttribute: true)
                ?? throw new JsonSerializationException(
                    "The article could not be converted to XML.");

            xmlDocument.Save(filePath);

            XmlDocument savedDocument = new();
            savedDocument.Load(filePath);

            string restoredJson = JsonConvert.SerializeXmlNode(
                savedDocument,
                Newtonsoft.Json.Formatting.None,
                omitRootObject: true);

            NewtonsoftArticleExport restoredArticle =
                JsonConvert.DeserializeObject<NewtonsoftArticleExport>(
                    restoredJson,
                    settings)
                ?? throw new JsonSerializationException(
                    "The XML did not contain an article.");

            Console.WriteLine("=== Newtonsoft XML article round-trip ===");
            Console.WriteLine(savedDocument.OuterXml);
            Console.WriteLine($"\nXML saved to: {filePath}");
            Console.WriteLine(
                $"Restored: {restoredArticle.Title} ({restoredArticle.Versions.Count} versions)");
        }
        catch (JsonException exception)
        {
            Console.WriteLine($"XML conversion failed: {exception.Message}");
        }
        catch (XmlException exception)
        {
            Console.WriteLine($"XML processing failed: {exception.Message}");
        }
        catch (IOException exception)
        {
            Console.WriteLine($"File operation failed: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.WriteLine($"Permission denied: {exception.Message}");
        }
    }
}
