using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// Represents a published article retrieved from the knowledge base.
    /// </summary>
    public class dtoArticle
    {
        /// <summary>
        /// The unique 128-bit identifier of the article.
        /// </summary>
        /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
        [Required]
        public Guid ArticleId { get; set; }
        
        /// <summary>
        /// The unique identifier of the author who created the article.
        /// Corresponds to the user_id in the `USER` table.
        /// </summary>
        /// <example>e2b9c3f0-4521-482a-9cb8-6cf4032d1844</example>
        [Required]
        public Guid AuthorId { get; set; }

        /// <summary>
        /// The title of the latest published version of the article.
        /// </summary>
        /// <example>Getting Started with .NET Framework 4.8</example>
        [Required]
        [MaxLength(255)]
        public string Title { get; set; }

        /// <summary>
        /// The UTC timestamp indicating when the article was first created.
        /// </summary>
        /// <example>2026-10-24T18:00:00Z</example>
        [Required]
        public DateTime CreatedAt { get; set; }
        
        public dtoArticle()
        {
            Title = string.Empty;
        }
    }

    /// <summary>
    /// Represents an article waiting for an editor's review.
    /// </summary>
    public class dtoPendingReviewArticleResponse
    {
        /// <summary>
        /// Unique ID of the article.
        /// </summary>
        /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
        public Guid ArticleId { get; set; }

        /// <summary>
        /// Unique ID of the article's version being reviewed.
        /// </summary>
        /// <example>a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d</example>
        public Guid VersionId { get; set; }

        /// <summary>
        /// Title of the article version.
        /// </summary>
        /// <example>Getting Started with ASP.NET Web API</example>
        public string Title { get; set; }

        /// <summary>
        /// Username of the Author who created the version.
        /// </summary>
        /// <example>jane_doe</example>
        public string AuthorUsername { get; set; }

        /// <summary>
        /// Date and time the version was created. This is not the submission time.
        /// </summary>
        /// <example>2026-12-10T10:30:00Z</example>
        public DateTime VersionCreatedAt { get; set; }
    }

    /// <summary>
    /// Article details and content returned to an Editor for review.
    /// </summary>
    public class dtoArticleReviewDetailsResponse
    {
        /// <summary>
        /// Unique ID of the article.
        /// </summary>
        /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
        public Guid ArticleId { get; set; }

        /// <summary>
        /// Unique ID of the version currently awaiting review.
        /// </summary>
        /// <example>a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d</example>
        public Guid VersionId { get; set; }

        /// <summary>
        /// Title of the article version.
        /// </summary>
        /// <example>Getting Started with ASP.NET Web API</example>
        public string Title { get; set; }

        /// <summary>
        /// Username of the Author who created the version.
        /// </summary>
        /// <example>jane_doe</example>
        public string AuthorUsername { get; set; }

        /// <summary>
        /// Date and time the version was created.
        /// </summary>
        /// <example>2026-12-10T10:30:00Z</example>
        public DateTime VersionCreatedAt { get; set; }

        /// <summary>
        /// Ordered content blocks that make up the article body.
        /// </summary>
        public List<dtoArticleReviewContentBlockResponse> Blocks { get; set; }

        public dtoArticleReviewDetailsResponse()
        {
            Blocks = new List<dtoArticleReviewContentBlockResponse>();
        }
    }

    /// <summary>
    /// One ordered content block in an article being reviewed.
    /// </summary>
    public class dtoArticleReviewContentBlockResponse
    {
        /// <summary>
        /// Content type, such as Text, Code, or Image.
        /// </summary>
        /// <example>Text</example>
        public string Type { get; set; }

        /// <summary>
        /// Text, code, or image URL stored in this block.
        /// </summary>
        /// <example>This article explains the request pipeline.</example>
        public string Content { get; set; }

        /// <summary>
        /// Position of this block in the article.
        /// </summary>
        /// <example>1</example>
        public int SequenceOrder { get; set; }
    }

    /// <summary>
    /// Decision and feedback an Editor submits for an article awaiting review.
    /// </summary>
    public class dtoArticleReviewDecisionRequest
    {
        /// <summary>
        /// The Editor's decision: Published, Rejected, or Needs Improvement.
        /// </summary>
        /// <example>Published</example>
        [Required(ErrorMessage = "A review decision is required.")]
        [StringLength(50)]
        public string Decision { get; set; }

        /// <summary>
        /// Feedback explaining the Editor's decision.
        /// </summary>
        /// <example>Clear and helpful article. Approved for readers.</example>
        [Required(ErrorMessage = "Review feedback is required.")]
        [StringLength(1000)]
        public string Feedback { get; set; }
    }

    /// <summary>Result of an Editor's decision for a specific article version.</summary>
    public class dtoArticleReviewDecisionResponse
    {
        /// <summary>Stable identifier shared by all versions of this article.</summary>
        public Guid ArticleId { get; set; }
        /// <summary>Identifier of the reviewed version.</summary>
        public Guid VersionId { get; set; }
        /// <summary>The saved decision.</summary>
        public string Decision { get; set; }
        /// <summary>Feedback saved with the decision.</summary>
        public string Feedback { get; set; }
    }
}
