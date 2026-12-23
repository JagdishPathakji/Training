using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents a published article retrieved from the knowledge base.
/// </summary>
public sealed class dtoArticle
{
    public Guid ArticleId { get; set; }
    public Guid AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<string> Categories { get; set; } = new List<string>();
    public List<string> Tags { get; set; } = new List<string>();
}

public sealed class dtoPendingReviewArticleResponse
{
    public Guid ArticleId { get; set; }
    public Guid VersionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public DateTime VersionCreatedAt { get; set; }
}

public sealed class dtoArticleReviewDetailsResponse
{
    public Guid ArticleId { get; set; }
    public Guid VersionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public DateTime VersionCreatedAt { get; set; }
    public List<dtoArticleReviewContentBlockResponse> Blocks { get; set; } = new List<dtoArticleReviewContentBlockResponse>();
}

public sealed class dtoArticleReviewContentBlockResponse
{
    public string Type { get; set; } = string.Empty;
    public string? Content { get; set; }
    public int SequenceOrder { get; set; }
}

public sealed class dtoArticleReviewDecisionRequest
{
    [Required(ErrorMessage = "A review decision is required.")]
    [StringLength(50)]
    public string Decision { get; set; } = string.Empty;

    [Required(ErrorMessage = "Review feedback is required.")]
    [StringLength(1000)]
    public string Feedback { get; set; } = string.Empty;
}

public sealed class dtoArticleReviewDecisionResponse
{
    public Guid ArticleId { get; set; }
    public Guid VersionId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
}