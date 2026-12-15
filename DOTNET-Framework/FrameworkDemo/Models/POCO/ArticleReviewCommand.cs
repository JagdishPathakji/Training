using System;

namespace FrameworkDemo.Models.POCO
{
    /// <summary>Values prepared by BL for recording an editor's decision.</summary>
    public class ArticleReviewCommand
    {
        public Guid ArticleId { get; set; }
        public Guid? VersionId { get; set; }
        public string EditorUsername { get; set; }
        public string Decision { get; set; }
        public string Feedback { get; set; }
    }
}
