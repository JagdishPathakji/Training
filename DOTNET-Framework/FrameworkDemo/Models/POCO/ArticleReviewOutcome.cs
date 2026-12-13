using System;

namespace FrameworkDemo.Models.POCO
{
    public class ArticleReviewOutcome
    {
        public bool EditorFound { get; set; }
        public bool PendingVersionFound { get; set; }
        public bool EditorIsAuthor { get; set; }
        public Guid VersionId { get; set; }
        public string AuthorUsername { get; set; }
    }
}
