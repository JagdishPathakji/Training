using CoreDemoProject.BusinessLogic;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;

namespace CoreDemoProject.Controllers;

[ApiController]
[Authorize]
[EnableRateLimiting("GeneralPolicy")]
public sealed class CLArticleController : ControllerBase
{
    private readonly IBLArticle _blArticle;

    public CLArticleController(IBLArticle blArticle)
    {
        _blArticle = blArticle;
    }

    [HttpGet("api/articles")]
    public async Task<IActionResult> GetAllArticles()
    {
        Response<List<dtoArticle>> result = await _blArticle.GetPublishedArticlesAsync();
        return Ok(result);
    }

    [HttpGet("api/articles/{id:guid}")]
    public async Task<IActionResult> GetArticleById(Guid id)
    {
        Response<dtoArticle> result = await _blArticle.GetPublishedArticleAsync(id);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(result);
    }

    [HttpPost("api/articles")]
    // HttpContext.User.IsInRole("Admin") to manually check the roles if needed
    [Authorize(Roles = "Author")]
    public async Task<IActionResult> CreateArticle([FromBody] dtoCreateArticleRequest request)
    {
        Response<dtoCreateArticleResponse> result =
            await _blArticle.CreateArticleAsync(request, User.Identity?.Name);

        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpDelete("api/articles/{id:guid}")]
    [Authorize(Roles = "Author")]
    public async Task<IActionResult> DeleteArticle(Guid id)
    {
        Response<bool> result = await _blArticle.DeleteArticleAsync(id, User.Identity?.Name);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(result);
    }

    [HttpPost("api/articles/{articleId:guid}/submit-for-review")]
    [HttpPost("api/articles/{articleId:guid}/versions/{versionId:guid}/submit-for-review")]
    [Authorize(Roles = "Author")]
    public async Task<IActionResult> SubmitForReview(Guid articleId, Guid? versionId = null)
    {
        Response<bool> result =
            await _blArticle.SubmitForReviewAsync(articleId, versionId, User.Identity?.Name);

        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(Response<object>.Success(new
        {
            articleId = articleId,
            versionId = versionId,
            status = "Pending Editor Review"
        }));
    }

    [HttpGet("api/articles/pending-review")]
    [Authorize(Roles = "Editor")]
    public async Task<IActionResult> GetPendingReviewArticles()
    {
        Response<List<dtoPendingReviewArticleResponse>> result =
            await _blArticle.GetPendingReviewArticlesAsync();
        return Ok(result);
    }

    [HttpGet("api/articles/{articleId:guid}/review-details")]
    [HttpGet("api/articles/{articleId:guid}/versions/{versionId:guid}/review-details")]
    [Authorize(Roles = "Editor")]
    public async Task<IActionResult> GetPendingReviewArticleDetails(Guid articleId, Guid? versionId = null)
    {
        Response<dtoArticleReviewDetailsResponse> result =
            await _blArticle.GetPendingReviewDetailsAsync(articleId, versionId);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(result);
    }

    [HttpPost("api/articles/{articleId:guid}/review-decision")]
    [HttpPost("api/articles/{articleId:guid}/versions/{versionId:guid}/review-decision")]
    [Authorize(Roles = "Editor")]
    public async Task<IActionResult> DecideArticleReview(
        Guid articleId,
        [FromBody] dtoArticleReviewDecisionRequest request,
        Guid? versionId = null)
    {
        Response<dtoArticleReviewDecisionResponse> result =
            await _blArticle.DecideReviewAsync(articleId, versionId, request, User.Identity?.Name);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(result);
    }

    [HttpGet("api/articles/{articleId:guid}/versions")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> GetArticleVersionHistory(Guid articleId)
    {
        Response<List<dtoArticleVersionHistoryResponse>> result =
            await _blArticle.GetVersionHistoryAsync(articleId);
        return Ok(result);
    }

    [HttpPost("api/articles/{articleId:guid}/versions")]
    [Authorize(Roles = "Author")]
    public async Task<IActionResult> CreateArticleVersion(
        Guid articleId, [FromBody] dtoCreateArticleRequest request)
    {
        Response<dtoCreateArticleResponse> result =
            await _blArticle.CreateNextVersionAsync(articleId, request, User.Identity?.Name);
        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return StatusCode((int)HttpStatusCode.Created, result);
    }
}