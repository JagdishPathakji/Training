namespace FinalDemo.Models.POCO;

public class ArticleVersion
{
    public Guid VersionId { get; set; }

    public Guid ArticleId { get; set; }

    public int VersionNumber { get; set; }

    public string Title { get; set; } = string.Empty;

    public int StatusId { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }
}