using CoreDemoProject.BusinessLogic;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;

namespace CoreDemoProject.Controllers;

[ApiController]
[Route("api/role-requests")]
[Authorize]
[EnableRateLimiting("GeneralPolicy")]
public sealed class CLRoleRequestController : ControllerBase
{
    private readonly IBLRoleRequest _blRoleRequest;

    public CLRoleRequestController(IBLRoleRequest blRoleRequest)
    {
        _blRoleRequest = blRoleRequest;
    }

    [HttpPost]
    public async Task<IActionResult> Submit([FromBody] dtoRoleRequestSubmission request)
    {
        Response<dtoRoleRequestCreatedResponse> result =
            await _blRoleRequest.SubmitAsync(request, User.Identity?.Name);

        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return StatusCode((int)HttpStatusCode.Created, result);
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> GetPendingRequests()
    {
        Response<List<dtoPendingRoleRequestResponse>> result =
            await _blRoleRequest.GetPendingAsync(User.IsInRole("SuperAdmin"));

        return Ok(result);
    }

    [HttpPost("{requestId:guid}/decision")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Decide(Guid requestId, [FromBody] dtoRoleRequestDecisionRequest request)
    {
        Response<dtoRoleRequestDecisionResponse> result = await _blRoleRequest.DecideAsync(
            requestId,
            request,
            User.Identity?.Name,
            User.IsInRole("SuperAdmin"));

        if (result.IsError)
            return StatusCode((int)result.ErrorStatusCode, result);

        return Ok(result);
    }
}