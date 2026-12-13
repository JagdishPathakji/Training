namespace FinalDemo.Models.POCO;

public class Article
{
    public Guid ArticleId { get; set; }

    public Guid AuthorId { get; set; }

    public Guid? CurrentPublishedVersionId { get; set; }

    public DateTime? CreatedAt { get; set; }
}