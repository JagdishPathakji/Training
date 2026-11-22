using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models
{
    /// <summary>
    /// Payload required to register a new user in the system.
    /// </summary>
    public class RegisterRequest
    {
        /// <summary>
        /// Unique username for the new account (3 to 100 characters).
        /// </summary>
        /// <example>john_doe</example>
        [Required(ErrorMessage = "Username is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters.")]
        public string Username { get; set; }

        /// <summary>
        /// Valid email address for the account.
        /// </summary>
        /// <example>john.doe@example.com</example>
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [StringLength(255)]
        public string Email { get; set; }

        /// <summary>
        /// Secure plain-text password (8 to 128 characters, max 72 UTF-8 bytes for BCrypt).
        /// </summary>
        /// <example>P@ssw0rd123!</example>
        [Required(ErrorMessage = "Password is required.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; }

        public RegisterRequest()
        {
            Username = string.Empty;
            Email = string.Empty;
            Password = string.Empty;
        }
    }

    /// <summary>
    /// Response returned upon successful user registration.
    /// </summary>
    public class RegisterResponse
    {
        /// <summary>
        /// Success status message.
        /// </summary>
        /// <example>Registration successful.</example>
        public string Message { get; set; }

        /// <summary>
        /// The newly generated unique user identifier.
        /// </summary>
        /// <example>e2b9c3f0-4521-482a-9cb8-6cf4032d1844</example>
        public Guid UserId { get; set; }

        /// <summary>
        /// The registered username.
        /// </summary>
        /// <example>john_doe</example>
        public string Username { get; set; }

        /// <summary>
        /// The registered email address.
        /// </summary>
        /// <example>john.doe@example.com</example>
        public string Email { get; set; }

        /// <summary>
        /// List of assigned roles for the newly created user (default: ['Author']).
        /// </summary>
        /// <example>["Author"]</example>
        public string[] Roles { get; set; }
    }
}
