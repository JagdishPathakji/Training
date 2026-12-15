using System;

namespace FrameworkDemo.Models.POCO
{
    /// <summary>Input prepared by BL for an article action that has no body DTO.</summary>
    public class ArticleAction
    {
        public Guid ArticleId { get; set; }
        public Guid? VersionId { get; set; }
        public string Username { get; set; }
    }
}
