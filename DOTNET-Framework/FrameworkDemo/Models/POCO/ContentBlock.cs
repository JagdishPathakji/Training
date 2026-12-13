using System;
namespace FrameworkDemo.Models.POCO
{
    /// <summary>Represents an ordered content block attached to an article version.</summary>
    public class ContentBlock
    {
        public Guid BlockId { get; set; }
        public Guid VersionId { get; set; }
        public int BlockTypeId { get; set; }
        public string ContentData { get; set; }
        public int SequenceOrder { get; set; }
    }
}
