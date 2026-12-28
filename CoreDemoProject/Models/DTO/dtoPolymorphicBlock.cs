using System.Text.Json.Serialization;

namespace CoreDemoProject.Models.DTO;

// System.Text.Json requires the "$type" discriminator property to appear first in incoming JSON objects.
/// <summary>
/// Represents the polymorphic base class for typed article content blocks.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(dtoTextBlock), typeDiscriminator: "text")]
[JsonDerivedType(typeof(dtoCodeBlock), typeDiscriminator: "code")]
[JsonDerivedType(typeof(dtoImageBlock), typeDiscriminator: "image")]
public abstract class dtoPolymorphicBlock
{
    /// <summary>
    /// Gets or sets the 1-based display order of the content block.
    /// </summary>
    public int SequenceOrder { get; set; }
}

/// <summary>
/// Represents a plain-text content block.
/// </summary>
public sealed class dtoTextBlock : dtoPolymorphicBlock
{
    /// <summary>
    /// Gets or sets the text body of the block.
    /// </summary>
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Represents a source code snippet content block.
/// </summary>
public sealed class dtoCodeBlock : dtoPolymorphicBlock
{
    /// <summary>
    /// Gets or sets the programming language identifier for syntax highlighting.
    /// </summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the raw source code content.
    /// </summary>
    public string Code { get; set; } = string.Empty;
}

/// <summary>
/// Represents an image content block.
/// </summary>
public sealed class dtoImageBlock : dtoPolymorphicBlock
{
    /// <summary>
    /// Gets or sets the URL of the image resource.
    /// </summary>
    public string ImageUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional caption describing the image.
    /// </summary>
    public string? Caption { get; set; }
}