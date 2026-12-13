using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// Represents a registered author in the knowledge base system.
    /// </summary>
    public class dtoAuthor
    {
        /// <summary>
        /// The unique 128-bit identifier of the author.
        /// </summary>
        /// <example>e2b9c3f0-4521-482a-9cb8-6cf4032d1844</example>
        [Required]
        public Guid UserId { get; set; }

        /// <summary>
        /// The unique username of the author.
        /// </summary>
        /// <example>john_doe</example>
        [Required]
        [StringLength(100)]
        public string Username { get; set; }

        /// <summary>
        /// The email address associated with the author account.
        /// </summary>
        /// <example>john.doe@example.com</example>
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        /// <summary>
        /// The UTC timestamp when the author account was created.
        /// </summary>
        /// <example>2026-10-24T18:00:00Z</example>
        [Required]
        public DateTime CreatedAt { get; set; }

        public dtoAuthor()
        {
            Username = string.Empty;
            Email = string.Empty;
        }
    }
}
