using Microsoft.AspNetCore.Mvc;
using KnowledgeBaseCore.Services;
using KnowledgeBaseCore.Data.Models;
using KnowledgeBaseCore.Contracts.Auth;
using Microsoft.AspNetCore.RateLimiting;

namespace KnowledgeBaseCore.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly RegistrationService _registrationService;
    private readonly LoginService _loginService;

    public AuthController(RegistrationService registrationService, LoginService loginService)
    {
        _registrationService = registrationService;
        _loginService = loginService;
    }

    [HttpGet("test-exception")]
    public IActionResult TestException()
    {
        throw new InvalidOperationException("Intentional test exception.");
    }

    [HttpPost("register")]
    [EnableRateLimiting("RegisterByIp")]
    public ActionResult<RegisterResponse> Register(
        [FromBody] RegisterRequest request)
    {
        UserRecord registeredUser =
            _registrationService.Register(request);

        RegisterResponse response = new RegisterResponse
        {
            Username = registeredUser.Username,
            Email = registeredUser.Email,
            CreatedAt = registeredUser.CreatedAt,
            Bio = registeredUser.Bio
        };

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }

    [HttpPost("login")]
    [EnableRateLimiting("LoginByIp")]
    public ActionResult<LoginResponse> Login(
    [FromBody] LoginRequest request)
    {
        string? accessToken = _loginService.Login(request);

        if (accessToken is null)
        {
            return Unauthorized();
        }

        LoginResponse response = new LoginResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer"
        };

        return Ok(response);
    }
}