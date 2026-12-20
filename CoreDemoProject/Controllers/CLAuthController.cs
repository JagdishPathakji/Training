using CoreDemoProject.BusinessLogic;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;

namespace CoreDemoProject.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("AuthPolicy")]
public sealed class CLAuthController : ControllerBase
{
    private readonly IBLAuth _blAuth;

    public CLAuthController(IBLAuth blAuth)
    {
        _blAuth = blAuth;
    }

    /// <summary>
    /// Registers a new account with the requested Reader or Author role.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] dtoRegisterRequest request)
    {
        Response<dtoRegisterResponse> result = await _blAuth.RegisterAsync(request);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return StatusCode((int)HttpStatusCode.Created, result);
    }

    /// <summary>
    /// Authenticates a user and issues a signed JWT Bearer access token.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] dtoLoginRequest request)
    {
        Response<dtoLoginResponse> result = await _blAuth.LoginAsync(request);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(result);
    }
}