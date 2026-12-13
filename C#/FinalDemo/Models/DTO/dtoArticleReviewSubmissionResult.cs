namespace FinalDemo.Models.DTO;

public class dtoArticleReviewSubmissionResult
{
    public Guid VersionId { get; set; }

    public string PreviousStatusName { get; set; } =
        string.Empty;

    public string CurrentStatusName { get; set; } =
        string.Empty;
}