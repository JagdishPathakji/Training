namespace FinalDemo.Models.POCO;

public class ContentBlock
{
    public Guid BlockId { get; set; }

    public Guid VersionId { get; set; }

    public int BlockTypeId { get; set; }

    public string? ContentData { get; set; }

    public int SequenceOrder { get; set; }
}