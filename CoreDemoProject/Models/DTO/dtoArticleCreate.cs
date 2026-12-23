using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

public sealed class dtoCreateArticleRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(255, ErrorMessage = "Title must not exceed 255 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "At least one block is required.")]
    [MinLength(1, ErrorMessage = "At least one block is required.")]
    public List<dtoCreateArticleBlockRequest> Blocks { get; set; } = new List<dtoCreateArticleBlockRequest>();
    public List<string> Categories { get; set; } = new List<string>();
    public List<string> Tags { get; set; } = new List<string>();
}

public sealed class dtoCreateArticleBlockRequest
{
    [Required(ErrorMessage = "Block type is required.")]
    [StringLength(50)]
    public string Type { get; set; } = string.Empty;

    [Required(ErrorMessage = "Block content is required.")]
    public string Content { get; set; } = string.Empty;
}

public sealed class dtoCreateArticleResponse
{
    public Guid ArticleId { get; set; }
    public Guid VersionId { get; set; }
    public int VersionNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public int BlockCount { get; set; }
    public List<string> Categories { get; set; } = new List<string>();
    public List<string> Tags { get; set; } = new List<string>();
}