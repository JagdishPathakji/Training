namespace CoreDemoProject.Models.DTO;

public sealed class dtoArticleVersionHistoryResponse
{
    public Guid ArticleId { get; set; }
    public Guid VersionId { get; set; }
    public int VersionNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<dtoArticleHistoryBlockResponse> Blocks { get; set; } = new List<dtoArticleHistoryBlockResponse>();
}

public sealed class dtoArticleHistoryBlockResponse
{
    public string Type { get; set; } = string.Empty;
    public string? Content { get; set; }
    public int SequenceOrder { get; set; }
}