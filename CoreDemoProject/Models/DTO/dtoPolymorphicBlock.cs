using System.Text.Json.Serialization;

namespace CoreDemoProject.Models.DTO;

// TypeDiscriminatorPropertyName = "$type": Tells JSON to include "$type": "code" (note: "$type" must appear first in each JSON object when deserializing!).
// [JsonDerivedType(typeof(dtoCodeBlock), "code")]: Maps "$type": "code" ↔ C# dtoCodeBlock.


/*
Without a JsonSerializerContext: by default System.Text.Json discovers 
[JsonPolymorphic] and [JsonDerivedType] using runtime reflection.

With a JsonSerializerContext: If you add 
[JsonSerializable(typeof(List<dtoPolymorphicBlock>))] to your context, 
the Source Generator reads those attributes at compile time and generates 
reflection-free polymorphic code too!
*/
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(dtoTextBlock), typeDiscriminator: "text")]
[JsonDerivedType(typeof(dtoCodeBlock), typeDiscriminator: "code")]
[JsonDerivedType(typeof(dtoImageBlock), typeDiscriminator: "image")]
public abstract class dtoPolymorphicBlock
{
    public int SequenceOrder { get; set; }
}

public sealed class dtoTextBlock : dtoPolymorphicBlock
{
    public string Text { get; set; } = string.Empty;
}

public sealed class dtoCodeBlock : dtoPolymorphicBlock
{
    public string Language { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public sealed class dtoImageBlock : dtoPolymorphicBlock
{
    public string ImageUrl { get; set; } = string.Empty;
    public string? Caption { get; set; }
}