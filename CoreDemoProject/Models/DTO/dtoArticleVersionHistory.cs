namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents a saved article version and its ordered content blocks in version history.
/// </summary>
public sealed class dtoArticleVersionHistoryResponse
{
    /// <summary>
    /// Gets or sets the unique identifier of the parent article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of this specific version.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the sequential version number.
    /// </summary>
    public int VersionNumber { get; set; }

    /// <summary>
    /// Gets or sets the title saved in this version.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the workflow status name of this version.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username of the author who created this version.
    /// </summary>
    public string AuthorUsername { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when this version was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the ordered content blocks belonging to this version.
    /// </summary>
    public List<dtoArticleHistoryBlockResponse> Blocks { get; set; } = new List<dtoArticleHistoryBlockResponse>();
}

/// <summary>
/// Represents an ordered content block within an article version history entry.
/// </summary>
public sealed class dtoArticleHistoryBlockResponse
{
    /// <summary>
    /// Gets or sets the block type name (Text, Code, or Image).
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the raw text, code snippet, or image URL content.
    /// </summary>
    public string? Content { get; set; }

    /// <summary>
    /// Gets or sets the 1-based display order of the block.
    /// </summary>
    public int SequenceOrder { get; set; }
}