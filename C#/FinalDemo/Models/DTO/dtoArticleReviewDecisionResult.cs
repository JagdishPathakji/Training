namespace FinalDemo.Models.DTO;

public class dtoArticleReviewDecisionResult
{
    public Guid ArticleId { get; set; }

    public Guid VersionId { get; set; }

    public string Decision { get; set; } = string.Empty;

    public bool IsPublished { get; set; }
}