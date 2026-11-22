using Microsoft.AspNetCore.Mvc;
using DotNetCore.Services;
using DotNetCore.Models;
using DotNetCore.Repositories;

namespace DotNetCore.Controllers
{
    [ApiController] 
    [Route("/api/auth")]
    public sealed class AuthController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly ITokenService _tokenService;

        public AuthController(
            IUserRepository userRepository,
            ITokenService tokenService)
        {
            _userRepository = userRepository;
            _tokenService = tokenService;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            UserAccount? user = _userRepository.FindByUsername(request.Username);

            if (user is null)
            {
                return Unauthorized();
            }

            bool passwordIsValid;
            try
            {
                passwordIsValid = BCrypt.Net.BCrypt.Verify(
                    request.Password,
                    user.PasswordHash);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return Unauthorized();
            }

            if (!passwordIsValid)
            {
                return Unauthorized();
            }

            string accessToken = _tokenService.CreateAccessToken(user);

            return Ok(new
            {
                AccessToken = accessToken,
                TokenType = "Bearer",
                Username = user.Username,
                Roles = user.Roles
            });
        }
    }
}