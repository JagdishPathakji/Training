namespace FinalDemo.Models.DTO;

public class dtoArticleReviewDecision
{
    public Guid VersionId { get; set; }

    public Guid EditorId { get; set; }

    public string Decision { get; set; } = string.Empty;

    public string Feedback { get; set; } = string.Empty;
}