using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// V1 representation of an article written by a specific author.
    /// </summary>
    public class dtoArticleAuthorV1Response
    {
        /// <summary>
        /// The unique 128-bit identifier of the article.
        /// </summary>
        /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
        [Required]
        public Guid ArticleId { get; set; }

        /// <summary>
        /// The title of the article.
        /// </summary>
        /// <example>Introduction to .NET Framework 4.8</example>
        [Required]
        public string Title { get; set; }

        /// <summary>
        /// The UTC timestamp when the article was created.
        /// </summary>
        /// <example>2026-10-24T18:00:00Z</example>
        [Required]
        public DateTime CreatedAt { get; set; }
    }
}
