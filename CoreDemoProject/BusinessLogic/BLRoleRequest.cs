using System.Net;
using CoreDemoProject.DbCalls;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using CoreDemoProject.Models.POCO;

namespace CoreDemoProject.BusinessLogic;

public interface IBLRoleRequest
{
    Task<Response<dtoRoleRequestCreatedResponse>> SubmitAsync(dtoRoleRequestSubmission request, string? username);
    Task<Response<List<dtoPendingRoleRequestResponse>>> GetPendingAsync(bool isSuperAdmin);
    Task<Response<dtoRoleRequestDecisionResponse>> DecideAsync(
        Guid requestId,
        dtoRoleRequestDecisionRequest request,
        string? reviewerUsername,
        bool isSuperAdmin);
}

public sealed class BLRoleRequest : IBLRoleRequest
{
    private readonly IDbRoleRequest _dbRoleRequest;
    private readonly ILogger<BLRoleRequest> _logger;

    public BLRoleRequest(IDbRoleRequest dbRoleRequest, ILogger<BLRoleRequest> logger)
    {
        _dbRoleRequest = dbRoleRequest;
        _logger = logger;
    }

    public async Task<Response<dtoRoleRequestCreatedResponse>> SubmitAsync(
        dtoRoleRequestSubmission request, string? username)
    {
        Response<string> presaveValidation = ValidateBeforePresave(request, username);
        if (presaveValidation.IsError)
        {
            return Response<dtoRoleRequestCreatedResponse>.Error(
                presaveValidation.Message!, presaveValidation.ErrorStatusCode);
        }

        RoleRequest objPoco = Presave(request, username!, presaveValidation.Data!);

        Response<bool> saveValidation = ValidateBeforeSave(objPoco);
        if (saveValidation.IsError)
        {
            return Response<dtoRoleRequestCreatedResponse>.Error(
                saveValidation.Message!, saveValidation.ErrorStatusCode);
        }

        bool saved = await _dbRoleRequest.SubmitAsync(objPoco);
        if (!saved)
        {
            return Response<dtoRoleRequestCreatedResponse>.Error(
                "You already have this role or have already requested it.", HttpStatusCode.Conflict);
        }

        _logger.LogInformation(
            "Role request {RequestId} submitted by {Username} for {RequestedRole}",
            objPoco.RequestId, objPoco.Username, objPoco.RequestedRole);

        return Response<dtoRoleRequestCreatedResponse>.Success(new dtoRoleRequestCreatedResponse
        {
            RequestId = objPoco.RequestId,
            RequestedRole = objPoco.RequestedRole,
            Status = objPoco.Status
        });
    }

    public async Task<Response<List<dtoPendingRoleRequestResponse>>> GetPendingAsync(bool isSuperAdmin)
    {
        List<dtoPendingRoleRequestResponse> lstPending = await _dbRoleRequest.GetPendingAsync(isSuperAdmin);
        return Response<List<dtoPendingRoleRequestResponse>>.Success(lstPending);
    }

    public async Task<Response<dtoRoleRequestDecisionResponse>> DecideAsync(
        Guid requestId,
        dtoRoleRequestDecisionRequest request,
        string? reviewerUsername,
        bool isSuperAdmin)
    {
        Response<string> presaveValidation = ValidateDecisionBeforePresave(request, reviewerUsername);
        if (presaveValidation.IsError)
        {
            return Response<dtoRoleRequestDecisionResponse>.Error(
                presaveValidation.Message!, presaveValidation.ErrorStatusCode);
        }

        RoleRequestDecision objPoco = PresaveDecision(requestId, request, reviewerUsername!, presaveValidation.Data!);

        Response<bool> saveValidation = ValidateDecisionBeforeSave(objPoco);
        if (saveValidation.IsError)
        {
            return Response<dtoRoleRequestDecisionResponse>.Error(
                saveValidation.Message!, saveValidation.ErrorStatusCode);
        }

        RoleRequestDecisionOutcome objOutcome = await _dbRoleRequest.DecideAsync(
            objPoco.RequestId,
            objPoco.ReviewerUsername,
            isSuperAdmin,
            objPoco.Decision,
            objPoco.ReviewNote);

        if (objOutcome.Code == "ReviewerNotFound")
        {
            return Response<dtoRoleRequestDecisionResponse>.Error(
                "Authenticated reviewer was not found.", HttpStatusCode.Unauthorized);
        }

        if (objOutcome.Code == "NotFound")
        {
            return Response<dtoRoleRequestDecisionResponse>.Error(
                "The pending request was not found.", HttpStatusCode.NotFound);
        }

        if (objOutcome.Code == "SelfReview" || objOutcome.Code == "AdminRequestForbidden")
        {
            return Response<dtoRoleRequestDecisionResponse>.Error(
                "The reviewer is not allowed to decide this request.", HttpStatusCode.Forbidden);
        }

        _logger.LogInformation(
            "Role request {RequestId} {Decision} by {Reviewer}",
            requestId, objOutcome.Decision, reviewerUsername);

        return Response<dtoRoleRequestDecisionResponse>.Success(new dtoRoleRequestDecisionResponse
        {
            RequestId = requestId,
            Decision = objOutcome.Decision
        });
    }

    private static Response<string> ValidateBeforePresave(dtoRoleRequestSubmission request, string? username)
    {
        string? role = NormalizeRequestedRole(request.RequestedRole);
        if (role == null)
        {
            return Response<string>.Error(
                "You may request Author, Editor, or Admin. SuperAdmin cannot be requested.",
                HttpStatusCode.BadRequest);
        }

        if (string.IsNullOrWhiteSpace(username))
            return Response<string>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        return Response<string>.Success(role);
    }

    private static RoleRequest Presave(dtoRoleRequestSubmission request, string username, string requestedRole)
    {
        return new RoleRequest
        {
            RequestId = Guid.NewGuid(),
            Username = username,
            RequestedRole = requestedRole,
            Reason = request.Reason,
            Status = "Pending"
        };
    }

    private static Response<bool> ValidateBeforeSave(RoleRequest request)
    {
        if (request.RequestId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.RequestedRole) ||
            request.Status != "Pending")
        {
            return Response<bool>.Error("Role request data is invalid.", HttpStatusCode.InternalServerError);
        }

        return Response<bool>.Success(true);
    }

    private static Response<string> ValidateDecisionBeforePresave(
        dtoRoleRequestDecisionRequest request, string? reviewerUsername)
    {
        string? decision = NormalizeDecision(request.Decision);
        if (decision == null)
            return Response<string>.Error("Decision must be Approved or Rejected.", HttpStatusCode.BadRequest);

        if (string.IsNullOrWhiteSpace(reviewerUsername))
            return Response<string>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        return Response<string>.Success(decision);
    }

    private static RoleRequestDecision PresaveDecision(
        Guid requestId, dtoRoleRequestDecisionRequest request, string reviewerUsername, string decision)
    {
        return new RoleRequestDecision
        {
            RequestId = requestId,
            ReviewerUsername = reviewerUsername,
            Decision = decision,
            ReviewNote = request.ReviewNote
        };
    }

    private static Response<bool> ValidateDecisionBeforeSave(RoleRequestDecision request)
    {
        if (request.RequestId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.ReviewerUsername) ||
            (request.Decision != "Approved" && request.Decision != "Rejected"))
        {
            return Response<bool>.Error("Role request decision data is invalid.", HttpStatusCode.BadRequest);
        }

        return Response<bool>.Success(true);
    }

    private static string? NormalizeRequestedRole(string requestedRole)
    {
        string trimmed = requestedRole.Trim();
        if (string.Equals(trimmed, "Author", StringComparison.OrdinalIgnoreCase)) return "Author";
        if (string.Equals(trimmed, "Editor", StringComparison.OrdinalIgnoreCase)) return "Editor";
        if (string.Equals(trimmed, "Admin", StringComparison.OrdinalIgnoreCase)) return "Admin";
        return null;
    }

    private static string? NormalizeDecision(string decision)
    {
        string trimmed = decision.Trim();
        if (string.Equals(trimmed, "Approved", StringComparison.OrdinalIgnoreCase)) return "Approved";
        if (string.Equals(trimmed, "Rejected", StringComparison.OrdinalIgnoreCase)) return "Rejected";
        return null;
    }
}