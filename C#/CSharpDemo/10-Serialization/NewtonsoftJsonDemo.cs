using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace CSharpDemo.Serialization;

internal sealed class NewtonsoftArticleExport
{
    [JsonProperty("articleId")]
    public Guid ArticleId { get; set; }

    [JsonProperty("authorId")]
    public Guid AuthorId { get; set; }

    [JsonProperty("title")]
    public string Title { get; set; } = "";

    [JsonProperty("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonProperty("tags")]
    public List<string> Tags { get; set; } = new();

    [JsonProperty("versions")]
    public List<NewtonsoftArticleVersionExport> Versions { get; set; } = new();
}

internal sealed class NewtonsoftArticleVersionExport
{
    [JsonProperty("versionNumber")]
    public int VersionNumber { get; set; }

    [JsonProperty("status")]
    public ArticleStatus Status { get; set; }

    [JsonProperty("contentBlocks")]
    public List<NewtonsoftContentBlockExport> ContentBlocks { get; set; } = new();
}

internal sealed class NewtonsoftContentBlockExport
{
    [JsonProperty("type")]
    public ContentBlockType Type { get; set; }

    [JsonProperty("content")]
    public string Content { get; set; } = "";
}

internal static class NewtonsoftArticleSample
{
    public static NewtonsoftArticleExport Create()
    {
        return new NewtonsoftArticleExport
        {
            ArticleId = Guid.NewGuid(),
            AuthorId = Guid.NewGuid(),
            Title = "Understanding SQL Joins",
            CreatedAt = new DateTime(2026, 10, 1, 8, 30, 0, DateTimeKind.Utc),
            Tags = new List<string> { "sql", "database", "tutorial" },
            Versions = new List<NewtonsoftArticleVersionExport>
            {
                new()
                {
                    VersionNumber = 1,
                    Status = ArticleStatus.Published,
                    ContentBlocks = new List<NewtonsoftContentBlockExport>
                    {
                        new()
                        {
                            Type = ContentBlockType.Heading,
                            Content = "What is a join?"
                        },
                        new()
                        {
                            Type = ContentBlockType.Paragraph,
                            Content = "A join combines related rows from database tables."
                        }
                    }
                },
                new()
                {
                    VersionNumber = 2,
                    Status = ArticleStatus.PendingReview,
                    ContentBlocks = new List<NewtonsoftContentBlockExport>
                    {
                        new()
                        {
                            Type = ContentBlockType.Code,
                            Content = "SELECT * FROM USER_ROLE;"
                        }
                    }
                }
            }
        };
    }

    public static JsonSerializerSettings CreateSettings()
    {
        return new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            Converters = { new StringEnumConverter() }
        };
    }
}

/// <summary>Demonstrates Newtonsoft.Json serialization with property annotations.</summary>
public static class NewtonsoftJsonDemo
{
    public static void Run()
    {
        string filePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "newtonsoft-knowledge-base-article.json");
        JsonSerializerSettings settings = NewtonsoftArticleSample.CreateSettings();

        try
        {
            string json = JsonConvert.SerializeObject(
                NewtonsoftArticleSample.Create(),
                settings);

            File.WriteAllText(filePath, json);

            NewtonsoftArticleExport restoredArticle =
                JsonConvert.DeserializeObject<NewtonsoftArticleExport>(
                    File.ReadAllText(filePath),
                    settings)
                ?? throw new JsonSerializationException(
                    "The JSON did not contain an article.");

            Console.WriteLine("=== Newtonsoft.Json article round-trip ===");
            Console.WriteLine(json);
            Console.WriteLine($"\nJSON saved to: {filePath}");
            Console.WriteLine(
                $"Restored: {restoredArticle.Title} ({restoredArticle.Versions.Count} versions)");
        }
        catch (JsonException exception)
        {
            Console.WriteLine($"JSON processing failed: {exception.Message}");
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
