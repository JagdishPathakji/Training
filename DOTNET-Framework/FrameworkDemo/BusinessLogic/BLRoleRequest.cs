using FrameworkDemo.DbCalls;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models.DTO;
using FrameworkDemo.Models.POCO;
using System;
using System.Collections.Generic;
using System.Net;

namespace FrameworkDemo.BusinessLogic
{
    public static class BLRoleRequest
    {
        public static Response<dtoRoleRequestCreatedResponse> Submit(
            dtoRoleRequestSubmission request, string username)
        {
            Response<string> validation = ValidateBeforePresave(request, username);
            if (validation.IsError)
                return Response<dtoRoleRequestCreatedResponse>.Error(
                    validation.Message, validation.ErrorStatusCode.Value);
            RoleRequest poco = Presave(request, username, validation.Data);
            Response<bool> saveValidation = ValidateBeforeSave(poco);
            if (saveValidation.IsError)
                return Response<dtoRoleRequestCreatedResponse>.Error(
                    saveValidation.Message, saveValidation.ErrorStatusCode.Value);

            if (!Save(poco))
                return Response<dtoRoleRequestCreatedResponse>.Error(
                    "You already have this role or have already requested it.", HttpStatusCode.Conflict);
            return Response<dtoRoleRequestCreatedResponse>.Success(
                new dtoRoleRequestCreatedResponse
                {
                    RequestId = poco.RequestId,
                    RequestedRole = poco.RequestedRole,
                    Status = poco.Status
                });
        }

        public static Response<string> ValidateBeforePresave(
            dtoRoleRequestSubmission request, string username)
        {
            if (request == null)
                return Response<string>.Error("Request body is required.", HttpStatusCode.BadRequest);
            string role = NormalizeRequestedRole(request.RequestedRole);
            if (role == null)
                return Response<string>.Error(
                    "You may request Author, Editor, or Admin. SuperAdmin cannot be requested.",
                    HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(username))
                return Response<string>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);
            return Response<string>.Success(role);
        }

        public static RoleRequest Presave(dtoRoleRequestSubmission request,
            string username, string requestedRole)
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

        public static Response<bool> ValidateBeforeSave(RoleRequest request)
        {
            if (request == null || request.RequestId == Guid.Empty ||
                String.IsNullOrWhiteSpace(request.Username) ||
                String.IsNullOrWhiteSpace(request.RequestedRole) ||
                request.Status != "Pending")
                return Response<bool>.Error(
                    "Role request data is invalid.", HttpStatusCode.InternalServerError);
            return Response<bool>.Success(true);
        }

        public static bool Save(RoleRequest request)
        {
            return DbRoleRequest.Submit(request);
        }

        public static List<dtoPendingRoleRequestResponse> GetPending(bool isSuperAdmin)
        {
            return DbRoleRequest.GetPending(isSuperAdmin);
        }

        public static Response<dtoRoleRequestDecisionResponse> Decide(
            Guid requestId, dtoRoleRequestDecisionRequest request,
            string reviewerUsername, bool isSuperAdmin)
        {
            if (request == null)
                return Response<dtoRoleRequestDecisionResponse>.Error(
                    "Request body is required.", HttpStatusCode.BadRequest);
            string decision = NormalizeDecision(request.Decision);
            if (decision == null)
                return Response<dtoRoleRequestDecisionResponse>.Error(
                    "Decision must be Approved or Rejected.", HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(reviewerUsername))
                return Response<dtoRoleRequestDecisionResponse>.Error(
                    "Authenticated username is missing.", HttpStatusCode.Unauthorized);

            RoleRequestDecisionOutcome outcome = SaveDecision(
                requestId, reviewerUsername, isSuperAdmin, decision, request.ReviewNote);
            if (outcome.Code == "ReviewerNotFound")
                return Response<dtoRoleRequestDecisionResponse>.Error(
                    "Authenticated reviewer was not found.", HttpStatusCode.Unauthorized);
            if (outcome.Code == "NotFound")
                return Response<dtoRoleRequestDecisionResponse>.Error(
                    "The pending request was not found.", HttpStatusCode.NotFound);
            if (outcome.Code == "SelfReview" || outcome.Code == "AdminRequestForbidden")
                return Response<dtoRoleRequestDecisionResponse>.Error(
                    "The reviewer is not allowed to decide this request.", HttpStatusCode.Forbidden);
            return Response<dtoRoleRequestDecisionResponse>.Success(
                new dtoRoleRequestDecisionResponse { RequestId = requestId, Decision = outcome.Decision });
        }

        public static RoleRequestDecisionOutcome SaveDecision(Guid requestId,
            string reviewerUsername, bool isSuperAdmin, string decision, string reviewNote)
        {
            return DbRoleRequest.Decide(requestId, reviewerUsername,
                isSuperAdmin, decision, reviewNote);
        }

        private static string NormalizeRequestedRole(string role)
        {
            if (String.Equals(role, "Author", StringComparison.OrdinalIgnoreCase)) return "Author";
            if (String.Equals(role, "Editor", StringComparison.OrdinalIgnoreCase)) return "Editor";
            if (String.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)) return "Admin";
            return null;
        }

        private static string NormalizeDecision(string decision)
        {
            if (String.Equals(decision, "Approved", StringComparison.OrdinalIgnoreCase)) return "Approved";
            if (String.Equals(decision, "Rejected", StringComparison.OrdinalIgnoreCase)) return "Rejected";
            return null;
        }
    }
}
