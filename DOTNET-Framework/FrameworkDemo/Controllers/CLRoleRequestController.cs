using FrameworkDemo.Models.DTO;
using FrameworkDemo.BusinessLogic;
using FrameworkDemo.Helpers;
using Swashbuckle.Swagger.Annotations;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Web.Http;
using System.Web.Http.Description;

namespace FrameworkDemo.Controllers
{
    [RoutePrefix("api/role-requests")]
    [Authorize]
    public class CLRoleRequestController : ApiController
    {
        /// <summary>
        /// Submits a request for an Author, Editor, or Admin role.
        /// </summary>
        /// <remarks>
        /// The signed-in user's identity determines who made the request.
        /// The request is saved as Pending; this action does not grant the role.
        /// SuperAdmin cannot be requested through this endpoint.
        /// </remarks>
        /// <param name="request">The requested role and optional reason.</param>
        /// <returns>Confirmation that the request is Pending.</returns>
        [HttpPost]
        [Route("")]
        [ResponseType(typeof(Response<dtoRoleRequestCreatedResponse>))]
        [SwaggerResponse(
            HttpStatusCode.Created,
            "The role request was saved as Pending.",
            typeof(Response<dtoRoleRequestCreatedResponse>))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "The request is invalid or the requested role is not allowed.")]
        [SwaggerResponse(
            HttpStatusCode.Conflict,
            "The user already has this role or already has a pending request for it.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected database or server error occurred.")]
        public IHttpActionResult Submit([FromBody] dtoRoleRequestSubmission request)
        {
            if (request == null)
                return Content(HttpStatusCode.BadRequest,
                    Response<object>.Error("Request body is required.", HttpStatusCode.BadRequest));
            if (!ModelState.IsValid)
                return Content(HttpStatusCode.BadRequest,
                    Response<object>.Error("Request validation failed.", HttpStatusCode.BadRequest));
            try
            {
                FrameworkDemo.Helpers.Response<dtoRoleRequestCreatedResponse> result =
                    BLRoleRequest.Submit(request, User.Identity.Name);
                if (result.IsError)
                    return Content(result.ErrorStatusCode.Value,
                        Response<object>.Error(result.Message, result.ErrorStatusCode.Value));
                return Content(HttpStatusCode.Created, result);
            }
            catch (Exception exception)
            {
                Debug.WriteLine("Unexpected error while submitting a role request:");
                Debug.WriteLine(exception);
                return Content(HttpStatusCode.InternalServerError,
                    Response<object>.Error("An unexpected role-request error occurred.", HttpStatusCode.InternalServerError));
            }
        }
        /// <summary>
        /// Lists pending role requests the signed-in reviewer is allowed to review.
        /// </summary>
        /// <remarks>
        /// Admins see Author and Editor requests. SuperAdmins also see Admin requests.
        /// This action only lists requests; it does not approve or reject them.
        /// </remarks>
        [HttpGet]
        [Route("pending")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        [ResponseType(typeof(Response<List<dtoPendingRoleRequestResponse>>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Pending role requests retrieved successfully.",
            typeof(Response<List<dtoPendingRoleRequestResponse>>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "The caller is not an Admin or SuperAdmin.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected database or server error occurred.")]
        public IHttpActionResult GetPendingRequests()
        {
            try
            {
                return Ok(Response<List<dtoPendingRoleRequestResponse>>.Success(
                    BLRoleRequest.GetPending(User.IsInRole("SuperAdmin"))));
            }
            catch (Exception exception)
            {
                Debug.WriteLine("Error while retrieving role requests:");
                Debug.WriteLine(exception);
                return Content(HttpStatusCode.InternalServerError,
                    Response<object>.Error("An unexpected role-request error occurred.", HttpStatusCode.InternalServerError));
            }
        }
        /// <summary>
        /// Approves or rejects a pending role request.
        /// </summary>
        /// <remarks>
        /// Admins may decide Author and Editor requests.
        /// Only SuperAdmins may decide Admin requests.
        /// Users cannot decide their own requests.
        /// </remarks>
        [HttpPost]
        [Route("{requestId:guid}/decision")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        [ResponseType(typeof(Response<dtoRoleRequestDecisionResponse>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "The role request was approved or rejected.",
            typeof(Response<dtoRoleRequestDecisionResponse>))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "The decision must be Approved or Rejected.")]
        [SwaggerResponse(
            HttpStatusCode.Forbidden,
            "The reviewer is not allowed to decide this request.")]
        [SwaggerResponse(
            HttpStatusCode.NotFound,
            "The pending request was not found.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected database or server error occurred.")]
        public IHttpActionResult Decide(Guid requestId, [FromBody] dtoRoleRequestDecisionRequest request)
        {
            if (request == null)
                return Content(HttpStatusCode.BadRequest,
                    Response<object>.Error("Request body is required.", HttpStatusCode.BadRequest));
            if (!ModelState.IsValid)
                return Content(HttpStatusCode.BadRequest,
                    Response<object>.Error("Request validation failed.", HttpStatusCode.BadRequest));
            try
            {
                FrameworkDemo.Helpers.Response<dtoRoleRequestDecisionResponse> result =
                    BLRoleRequest.Decide(requestId, request, User.Identity.Name,
                        User.IsInRole("SuperAdmin"));
                if (result.IsError)
                    return Content(result.ErrorStatusCode.Value,
                        Response<object>.Error(result.Message, result.ErrorStatusCode.Value));
                return Ok(result);
            }
            catch (Exception exception)
            {
                Debug.WriteLine("Error while deciding a role request:");
                Debug.WriteLine(exception);
                return Content(HttpStatusCode.InternalServerError,
                    Response<object>.Error("An unexpected role-request error occurred.", HttpStatusCode.InternalServerError));
            }
        }
    }
}
