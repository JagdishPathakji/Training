using System;
namespace FrameworkDemo.Models.POCO
{
    /// <summary>Represents an article record stored in the database.</summary>
    public class Article
    {
        public Guid ArticleId { get; set; }
        public Guid AuthorId { get; set; }
        public Guid? CurrentPublishedVersionId { get; set; }
    }
}
