using System;

namespace FrameworkDemo.Models.POCO
{
    public class RefreshToken
    {
        public int TokenId { get; set; }

        public Guid UserId { get; set; }

        public Guid FamilyId { get; set; }

        public string TokenHash { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }

        public int? ReplacedByTokenId { get; set; }
    }
}