using System.Text.Json.Serialization;
using CoreDemoProject.Models.DTO;

namespace CoreDemoProject.Helpers;

/// <summary>
/// Compile-time JSON source generator context (zero runtime reflection for registered types).
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Response<List<dtoArticle>>))]
public sealed partial class KnowledgeBaseJsonContext : JsonSerializerContext
{
}