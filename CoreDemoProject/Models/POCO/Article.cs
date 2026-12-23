namespace CoreDemoProject.Models.POCO;

public sealed class Article
{
    public Guid ArticleId { get; set; }
    public Guid AuthorId { get; set; }
    public Guid? CurrentPublishedVersionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<int> CategoryIds { get; set; } = new List<int>();
    public List<string> TagNames { get; set; } = new List<string>();
}

public sealed class ArticleVersion
{
    public Guid VersionId { get; set; }
    public Guid ArticleId { get; set; }
    public int VersionNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public int StatusId { get; set; }
    public Guid CreatedBy { get; set; }
}

public sealed class ContentBlock
{
    public Guid BlockId { get; set; }
    public Guid VersionId { get; set; }
    public int BlockTypeId { get; set; }
    public string ContentData { get; set; } = string.Empty;
    public int SequenceOrder { get; set; }
}

public sealed class ArticleAction
{
    public Guid ArticleId { get; set; }
    public Guid? VersionId { get; set; }
    public string Username { get; set; } = string.Empty;
}

public sealed class ArticleReviewCommand
{
    public Guid ArticleId { get; set; }
    public Guid? VersionId { get; set; }
    public string EditorUsername { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
}

public sealed class ArticleReviewOutcome
{
    public bool EditorFound { get; set; }
    public bool PendingVersionFound { get; set; }
    public bool EditorIsAuthor { get; set; }
    public Guid VersionId { get; set; }
    public string AuthorUsername { get; set; } = string.Empty;
}