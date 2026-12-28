using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents a published article retrieved from the knowledge base.
/// </summary>
public sealed class dtoArticle
{
    /// <summary>
    /// Gets or sets the unique identifier of the article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the author who created the article.
    /// </summary>
    public Guid AuthorId { get; set; }

    /// <summary>
    /// Gets or sets the title of the currently published version.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when the article was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the category names assigned to the article.
    /// </summary>
    public List<string> Categories { get; set; } = new List<string>();

    /// <summary>
    /// Gets or sets the tag names assigned to the article.
    /// </summary>
    public List<string> Tags { get; set; } = new List<string>();
}

/// <summary>
/// Represents a summary of an article version awaiting editor review.
/// </summary>
public sealed class dtoPendingReviewArticleResponse
{
    /// <summary>
    /// Gets or sets the unique identifier of the article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the version awaiting review.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the title of the article version.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username of the author who created the version.
    /// </summary>
    public string AuthorUsername { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when the version was created.
    /// </summary>
    public DateTime VersionCreatedAt { get; set; }
}

/// <summary>
/// Represents the full details and content blocks of an article awaiting editor review.
/// </summary>
public sealed class dtoArticleReviewDetailsResponse
{
    /// <summary>
    /// Gets or sets the unique identifier of the article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the version awaiting review.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the title of the article version.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username of the author who created the version.
    /// </summary>
    public string AuthorUsername { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when the version was created.
    /// </summary>
    public DateTime VersionCreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the ordered list of content blocks in the version.
    /// </summary>
    public List<dtoArticleReviewContentBlockResponse> Blocks { get; set; } = new List<dtoArticleReviewContentBlockResponse>();
}

/// <summary>
/// Represents a single content block returned within an editor review details response.
/// </summary>
public sealed class dtoArticleReviewContentBlockResponse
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

/// <summary>
/// Represents the review decision and feedback submitted by an editor.
/// </summary>
public sealed class dtoArticleReviewDecisionRequest
{
    /// <summary>
    /// Gets or sets the editor's decision (Published, Rejected, or Needs Improvement).
    /// </summary>
    [Required(ErrorMessage = "A review decision is required.")]
    [StringLength(50)]
    public string Decision { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the feedback explaining the editor's decision.
    /// </summary>
    [Required(ErrorMessage = "Review feedback is required.")]
    [StringLength(1000)]
    public string Feedback { get; set; } = string.Empty;
}

/// <summary>
/// Represents the confirmation returned after an editor saves a review decision.
/// </summary>
public sealed class dtoArticleReviewDecisionResponse
{
    /// <summary>
    /// Gets or sets the identifier of the reviewed article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the reviewed article version.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the saved decision value.
    /// </summary>
    public string Decision { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the feedback recorded with the decision.
    /// </summary>
    public string Feedback { get; set; } = string.Empty;
}