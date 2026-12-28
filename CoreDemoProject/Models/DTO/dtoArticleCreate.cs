using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents the request payload for creating a new article draft or a new article version.
/// </summary>
public sealed class dtoCreateArticleRequest
{
    /// <summary>
    /// Gets or sets the headline title for the article version.
    /// </summary>
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(255, ErrorMessage = "Title must not exceed 255 characters.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the ordered sequence of content blocks for the version.
    /// </summary>
    [Required(ErrorMessage = "At least one block is required.")]
    [MinLength(1, ErrorMessage = "At least one block is required.")]
    public List<dtoCreateArticleBlockRequest> Blocks { get; set; } = new List<dtoCreateArticleBlockRequest>();

    /// <summary>
    /// Gets or sets the optional list of pre-existing category names assigned during article creation.
    /// </summary>
    public List<string> Categories { get; set; } = new List<string>();

    /// <summary>
    /// Gets or sets the optional list of tag names assigned during article creation.
    /// </summary>
    public List<string> Tags { get; set; } = new List<string>();
}

/// <summary>
/// Represents an individual content block within an article creation request.
/// </summary>
public sealed class dtoCreateArticleBlockRequest
{
    /// <summary>
    /// Gets or sets the block type name (Text, Code, or Image).
    /// </summary>
    [Required(ErrorMessage = "Block type is required.")]
    [StringLength(50)]
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the raw text, code snippet, or image URL content.
    /// </summary>
    [Required(ErrorMessage = "Block content is required.")]
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// Represents the response returned after creating a draft article or version.
/// </summary>
public sealed class dtoCreateArticleResponse
{
    /// <summary>
    /// Gets or sets the unique identifier of the article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the newly created draft version.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the sequential version number.
    /// </summary>
    public int VersionNumber { get; set; }

    /// <summary>
    /// Gets or sets the initial workflow status (always Draft).
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the total number of content blocks saved.
    /// </summary>
    public int BlockCount { get; set; }

    /// <summary>
    /// Gets or sets the validated category names linked to the article.
    /// </summary>
    public List<string> Categories { get; set; } = new List<string>();

    /// <summary>
    /// Gets or sets the normalized tag names linked to the article.
    /// </summary>
    public List<string> Tags { get; set; } = new List<string>();
}