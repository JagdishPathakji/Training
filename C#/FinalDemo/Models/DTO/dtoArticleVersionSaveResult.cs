namespace FinalDemo.Models.DTO;

public class dtoArticleVersionSaveResult
{
    public Guid ArticleId { get; set; }

    public Guid VersionId { get; set; }

    public int VersionNumber { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public int BlockCount { get; set; }
}