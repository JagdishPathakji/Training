using System.ComponentModel.DataAnnotations;

namespace DotNetCore.Models
{
    /*
    This class is the shape of the JSON body sent to POST /api/auth/login.  
    */
    public sealed class LoginRequest
    {
        [Required]
        [StringLength(255)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}