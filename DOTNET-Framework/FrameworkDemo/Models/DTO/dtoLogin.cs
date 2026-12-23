using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// Payload required to authenticate and obtain a JWT bearer token.
    /// </summary>
    public class dtoLoginRequest
    {
        /// <summary>
        /// The registered username or email address.
        /// </summary>
        /// <example>john_doe</example>
        [Required(ErrorMessage = "Identifier is required.")]
        [StringLength(255)]
        public string Identifier { get; set; }

        /// <summary>
        /// The user's account password.
        /// </summary>
        /// <example>P@ssw0rd123!</example>
        [Required(ErrorMessage = "Password is required.")]
        [StringLength(128, MinimumLength = 8)]
        public string Password { get; set; }

        public dtoLoginRequest()
        {
            Identifier = string.Empty;
            Password = string.Empty;
        }
    }

    /// <summary>
    /// Response returned upon successful authentication containing the JWT bearer token.
    /// </summary>
    public class dtoLoginResponse
    {
        /// <summary>
        /// Success status message.
        /// </summary>
        /// <example>Login successful.</example>
        public string Message { get; set; }

        /// <summary>
        /// The signed JWT access token.
        /// </summary>
        /// <example>eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...</example>
        public string AccessToken { get; set; }

        /// <summary>
        /// The authorization token type (always 'Bearer').
        /// </summary>
        /// <example>Bearer</example>
        public string TokenType { get; set; }

        /// <summary>
        /// Token expiration duration in seconds (e.g. 1800 for 30 minutes).
        /// </summary>
        /// <example>1800</example>
        public int ExpiresIn { get; set; }

        /// <summary>
        /// The unique identifier of the authenticated user.
        /// </summary>
        /// <example>e2b9c3f0-4521-482a-9cb8-6cf4032d1844</example>
        public Guid UserId { get; set; }

        /// <summary>
        /// The authenticated username.
        /// </summary>
        /// <example>john_doe</example>
        public string Username { get; set; }

        /// <summary>
        /// The authenticated email address.
        /// </summary>
        /// <example>john.doe@example.com</example>
        public string Email { get; set; }

        /// <summary>
        /// The list of role names assigned to the authenticated user.
        /// </summary>
        /// <example>["Author"]</example>
        public List<string> Roles { get; set; }

        /// <summary>
        /// The refresh token used to obtain a new access token.
        /// </summary>
        public string RefreshToken { get; set; }

        /// <summary>
        /// Refresh token expiration time in UTC.
        /// </summary>
        public DateTime RefreshTokenExpiresAt { get; set; }
    }
}
