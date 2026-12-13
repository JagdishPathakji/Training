namespace FinalDemo.Models.DTO;

public class dtoArticle
{
    // null = create a new Article with Version 1.
    // value = create the next version of this Article.
    public Guid? ArticleId { get; set; }

    public Guid AuthorId { get; set; }

    public string Title { get; set; } = string.Empty;

    public List<dtoContentBlock> lstContentBlock { get; set; } =
        new List<dtoContentBlock>();

    public List<int> lstCategoryId { get; set; } =
        new List<int>();

    public List<int> lstTagId { get; set; } =
        new List<int>();
}