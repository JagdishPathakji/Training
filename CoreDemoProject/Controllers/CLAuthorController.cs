using CoreDemoProject.BusinessLogic;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoreDemoProject.Controllers;

[ApiController]
[Route("api/authors")]
[Authorize]
[EnableRateLimiting("GeneralPolicy")]
public sealed class CLAuthorController : ControllerBase
{
    private readonly IBLAuthor _blAuthor;

    public CLAuthorController(IBLAuthor blAuthor)
    {
        _blAuthor = blAuthor;
    }

    /// <summary>
    /// Retrieves a list of all registered authors in the knowledge base.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAllAuthors()
    {
        Response<List<dtoAuthor>> result = await _blAuthor.GetAllAsync();
        return Ok(result);
    }
}