using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// Payload required to create a new draft article with content blocks.
    /// </summary>
    public class dtoCreateArticleRequest
    {
        /// <summary>
        /// The headline title for the article.
        /// </summary>
        /// <example>Deep Dive into ASP.NET Web API 2 Architecture</example>
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(255, ErrorMessage = "Title must not exceed 255 characters.")]
        public string Title { get; set; }

        /// <summary>
        /// Ordered sequence of content blocks that make up the article body. Must contain at least one block.
        /// </summary>
        [Required(ErrorMessage = "At least one block is required.")]
        public List<dtoCreateArticleBlockRequest> Blocks { get; set; }
    }

    /// <summary>
    /// Represents an individual content section within an article.
    /// </summary>
    public class dtoCreateArticleBlockRequest
    {
        /// <summary>
        /// The type of block. Allowed values: 'Text', 'Code', or 'Image'.
        /// </summary>
        /// <example>Text</example>
        [Required(ErrorMessage = "Block type is required.")]
        [StringLength(50)]
        public string Type { get; set; }

        /// <summary>
        /// The raw text, code snippet, or image URL content.
        /// </summary>
        /// <example>ASP.NET Web API uses a message handler pipeline to process incoming HTTP requests.</example>
        [Required(ErrorMessage = "Block content is required.")]
        public string Content { get; set; }
    }

    /// <summary>
    /// Represents the response returned after successfully creating a draft article.
    /// </summary>
    public class dtoCreateArticleResponse
    {
        /// <summary>
        /// The newly generated unique ID for the article.
        /// </summary>
        /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
        public Guid ArticleId { get; set; }

        /// <summary>
        /// The unique ID of the first draft version created.
        /// </summary>
        /// <example>a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d</example>
        public Guid VersionId { get; set; }

        /// <summary>
        /// The version number, initialized to 1 for new articles.
        /// </summary>
        /// <example>1</example>
        public int VersionNumber { get; set; }

        /// <summary>
        /// Initial workflow status of the article version (always 'Draft').
        /// </summary>
        /// <example>Draft</example>
        public string Status { get; set; }

        /// <summary>
        /// The total count of content blocks inserted.
        /// </summary>
        /// <example>2</example>
        public int BlockCount { get; set; }
    }
}
