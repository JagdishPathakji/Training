using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Options
{
    public sealed class DatabaseOptions
    {
        public const string SectionName = "ConnectionStrings";

        [Required(ErrorMessage = "ConnectionStrings:KnowledgeBase is required.")]
        public string KnowledgeBase { get; set; } = string.Empty;
    }
}
