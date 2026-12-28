namespace CoreDemoProject.Models.POCO;

/// <summary>
/// Represents an article entity mapped to the ARTICLE table.
/// </summary>
public sealed class Article
{
    /// <summary>
    /// Gets or sets the unique identifier of the article.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the author who owns the article.
    /// </summary>
    public Guid AuthorId { get; set; }

    /// <summary>
    /// Gets or sets the currently published version identifier, if published.
    /// </summary>
    public Guid? CurrentPublishedVersionId { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp when the article was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the validated category identifiers to link in ARTICLE_CATEGORY.
    /// </summary>
    public List<int> CategoryIds { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the normalized tag names to link in ARTICLE_TAG.
    /// </summary>
    public List<string> TagNames { get; set; } = new List<string>();
}

/// <summary>
/// Represents a specific version of an article mapped to ARTICLE_VERSION.
/// </summary>
public sealed class ArticleVersion
{
    /// <summary>
    /// Gets or sets the unique identifier of the article version.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the parent article identifier.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the sequential version number within the article.
    /// </summary>
    public int VersionNumber { get; set; }

    /// <summary>
    /// Gets or sets the title of this article version.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the foreign key identifier of the version's workflow status.
    /// </summary>
    public int StatusId { get; set; }

    /// <summary>
    /// Gets or sets the user identifier of the author who created this version.
    /// </summary>
    public Guid CreatedBy { get; set; }
}

/// <summary>
/// Represents an ordered content block belonging to an article version.
/// </summary>
public sealed class ContentBlock
{
    /// <summary>
    /// Gets or sets the unique identifier of the content block.
    /// </summary>
    public Guid BlockId { get; set; }

    /// <summary>
    /// Gets or sets the parent article version identifier.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the foreign key identifier of the block type.
    /// </summary>
    public int BlockTypeId { get; set; }

    /// <summary>
    /// Gets or sets the raw text, code snippet, or image URL content.
    /// </summary>
    public string ContentData { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the 1-based display order of the block within the version.
    /// </summary>
    public int SequenceOrder { get; set; }
}

/// <summary>
/// Represents an internal author action command such as delete or submit for review.
/// </summary>
public sealed class ArticleAction
{
    /// <summary>
    /// Gets or sets the target article identifier.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the optional target version identifier.
    /// </summary>
    public Guid? VersionId { get; set; }

    /// <summary>
    /// Gets or sets the username of the authenticated author performing the action.
    /// </summary>
    public string Username { get; set; } = string.Empty;
}

/// <summary>
/// Represents an internal editor review command prepared by the business logic layer.
/// </summary>
public sealed class ArticleReviewCommand
{
    /// <summary>
    /// Gets or sets the identifier of the article under review.
    /// </summary>
    public Guid ArticleId { get; set; }

    /// <summary>
    /// Gets or sets the optional specific version identifier under review.
    /// </summary>
    public Guid? VersionId { get; set; }

    /// <summary>
    /// Gets or sets the username of the reviewing editor.
    /// </summary>
    public string EditorUsername { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the normalized review decision (Published, Rejected, or Needs Improvement).
    /// </summary>
    public string Decision { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the editor's review feedback.
    /// </summary>
    public string Feedback { get; set; } = string.Empty;
}

/// <summary>
/// Represents the internal database outcome of recording an editor review decision.
/// </summary>
public sealed class ArticleReviewOutcome
{
    /// <summary>
    /// Gets or sets a value indicating whether the editor account was found.
    /// </summary>
    public bool EditorFound { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a matching pending version was found.
    /// </summary>
    public bool PendingVersionFound { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the editor is also the article's author.
    /// </summary>
    public bool EditorIsAuthor { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the reviewed article version.
    /// </summary>
    public Guid VersionId { get; set; }

    /// <summary>
    /// Gets or sets the username of the author who created the reviewed version.
    /// </summary>
    public string AuthorUsername { get; set; } = string.Empty;
}