using System;
using System.Collections.Generic;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>One saved version and its ordered content blocks.</summary>
    public class dtoArticleVersionHistoryResponse
    {
        /// <summary>Stable identifier shared by every version of this article.</summary>
        public Guid ArticleId { get; set; }
        /// <summary>Unique identifier for this specific saved version.</summary>
        public Guid VersionId { get; set; }
        /// <summary>Version sequence number within this article.</summary>
        public int VersionNumber { get; set; }
        /// <summary>Title saved in this version.</summary>
        public string Title { get; set; }
        /// <summary>Workflow status of this version.</summary>
        public string Status { get; set; }
        /// <summary>Username of the person who created this version.</summary>
        public string AuthorUsername { get; set; }
        /// <summary>Date and time this version was created.</summary>
        public DateTime CreatedAt { get; set; }
        /// <summary>Content blocks in their saved order.</summary>
        public List<dtoArticleHistoryBlockResponse> Blocks { get; set; }

        public dtoArticleVersionHistoryResponse()
        {
            Blocks = new List<dtoArticleHistoryBlockResponse>();
        }
    }

    /// <summary>One ordered text, code, or image block in an article version.</summary>
    public class dtoArticleHistoryBlockResponse
    {
        /// <summary>Content block type, such as Text, Code, or Image.</summary>
        public string Type { get; set; }
        /// <summary>Text, code, or image URL stored by the version.</summary>
        public string Content { get; set; }
        /// <summary>Position of this block within the version.</summary>
        public int SequenceOrder { get; set; }
    }
}
