using System;
namespace FrameworkDemo.Models.POCO
{
    /// <summary>Represents one stored version of an article.</summary>
    public class ArticleVersion
    {
        public Guid VersionId { get; set; }
        public Guid ArticleId { get; set; }
        public int VersionNumber { get; set; }
        public string Title { get; set; }
        public int StatusId { get; set; }
        public Guid CreatedBy { get; set; }
    }
}
