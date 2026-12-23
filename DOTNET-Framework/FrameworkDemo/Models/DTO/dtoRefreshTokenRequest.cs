using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// Request containing the refresh token used to obtain a new access token.
    /// </summary>
    public class dtoRefreshTokenRequest
    {
        /// <summary>
        /// The refresh token received during login or the previous refresh.
        /// </summary>
        [Required(ErrorMessage = "Refresh token is required.")]
        public string RefreshToken { get; set; }
    }
}