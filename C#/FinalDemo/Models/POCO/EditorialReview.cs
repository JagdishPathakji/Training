namespace FinalDemo.Models.POCO;

public class EditorialReview
{
    public Guid ReviewId { get; set; }

    public Guid VersionId { get; set; }

    public Guid EditorId { get; set; }

    public string Decision { get; set; } = string.Empty;

    public string Feedback { get; set; } = string.Empty;

    public DateTime? ReviewedAt { get; set; }
}