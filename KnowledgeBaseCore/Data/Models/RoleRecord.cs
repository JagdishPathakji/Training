using ServiceStack.DataAnnotations;

namespace KnowledgeBaseCore.Data.Models
{
    [Alias("ROLE")]
    public sealed class RoleRecord
    {
        [PrimaryKey]
        [Alias("role_id")]
        public int RoleId { get; set; }

        [Alias("role_name")]
        public string RoleName { get; set; } = string.Empty;
    }
}
