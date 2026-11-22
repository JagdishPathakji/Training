using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models
{
    /// <summary>
    /// Represents a published article retrieved from the knowledge base.
    /// </summary>
    public class Article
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
        
        public Article()
        {
            Title = string.Empty;
        }
    }
}