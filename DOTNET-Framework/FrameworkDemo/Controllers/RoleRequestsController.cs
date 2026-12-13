using FrameworkDemo.Database;
using FrameworkDemo.Models;
using MySql.Data.MySqlClient;
using Org.BouncyCastle.Utilities;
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
    public class RoleRequestsController : ApiController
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
        [ResponseType(typeof(RoleRequestCreatedResponse))]
        [SwaggerResponse(
            HttpStatusCode.Created,
            "The role request was saved as Pending.",
            typeof(RoleRequestCreatedResponse))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "The request is invalid or the requested role is not allowed.")]
        [SwaggerResponse(
            HttpStatusCode.Conflict,
            "The user already has this role or already has a pending request for it.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected database or server error occurred.")]
        public IHttpActionResult Submit(
            [FromBody] RoleRequestSubmission request)
        {

            try
            {
                if (request == null)
                {
                    return BadRequest("Request body is required.");
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                string requestedRole = request.RequestedRole.Trim();

                if (String.Equals(
                    requestedRole,
                    "Author",
                    StringComparison.OrdinalIgnoreCase))
                {
                    requestedRole = "Author";
                }
                else if (String.Equals(
                    requestedRole,
                    "Editor",
                    StringComparison.OrdinalIgnoreCase))
                {
                    requestedRole = "Editor";
                }
                else if (String.Equals(
                    requestedRole,
                    "Admin",
                    StringComparison.OrdinalIgnoreCase))
                {
                    requestedRole = "Admin";
                }
                else
                {
                    return BadRequest(
                        "You may request Author, Editor, or Admin. " +
                        "SuperAdmin cannot be requested.");
                }

                string username = User.Identity.Name;

                if (String.IsNullOrWhiteSpace(username))
                {
                    return Unauthorized();
                }

                Guid requestId = Guid.NewGuid();

                string insertQuery = @"
                    INSERT INTO ROLE_REQUEST
                        (request_id, user_id, requested_role_id, request_reason)
                    SELECT
                        UUID_TO_BIN(@RequestId, 1),
                        u.user_id,
                        r.role_id,
                        @Reason
                    FROM `USER` u
                    INNER JOIN ROLE r
                        ON r.role_name = @RequestedRole
                    WHERE u.username = @Username
                      AND NOT EXISTS
                      (
                          SELECT 1
                          FROM USER_ROLE ur
                          WHERE ur.user_id = u.user_id
                            AND ur.role_id = r.role_id
                      )
                      AND NOT EXISTS
                      (
                          SELECT 1
                          FROM ROLE_REQUEST existing
                          WHERE existing.user_id = u.user_id
                            AND existing.requested_role_id = r.role_id
                            AND existing.status = 'Pending'
                      );";

                using (MySqlConnection connection =
                    DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command =
                        new MySqlCommand(insertQuery, connection))
                    {
                        command.Parameters.Add(
                            "@RequestId",
                            MySqlDbType.VarChar,
                            36).Value = requestId.ToString();

                        command.Parameters.Add(
                            "@RequestedRole",
                            MySqlDbType.VarChar,
                            50).Value = requestedRole;

                        command.Parameters.Add(
                            "@Username",
                            MySqlDbType.VarChar,
                            100).Value = username;

                        command.Parameters.Add(
                            "@Reason",
                            MySqlDbType.Text).Value =
                                (object)request.Reason ?? DBNull.Value;

                        int rowsInserted = command.ExecuteNonQuery();

                        if (rowsInserted == 0)
                        {
                            return Content(
                                HttpStatusCode.Conflict,
                                new
                                {
                                    message =
                                        "You already have this role or have " +
                                        "already requested it."
                                });
                        }
                    }
                }

                RoleRequestCreatedResponse response =
                    new RoleRequestCreatedResponse
                    {
                        RequestId = requestId,
                        RequestedRole = requestedRole,
                        Status = "Pending"
                    };

                return Content(HttpStatusCode.Created, response);
            }
            catch(MySqlException exception)
            {
                Debug.WriteLine("Database error while submitting a role request:");
                Debug.WriteLine(exception);

                return InternalServerError();
            }
            catch(Exception exception)
            {
                Debug.WriteLine("Unexpected error while submitting a role request:");
                Debug.WriteLine(exception);
                return InternalServerError();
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
        [ResponseType(typeof(List<PendingRoleRequestResponse>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Pending role requests retrieved successfully.",
            typeof(List<PendingRoleRequestResponse>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "The caller is not an Admin or SuperAdmin.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected database or server error occurred.")]
        public IHttpActionResult GetPendingRequests()
        {
            bool isSuperAdmin = User.IsInRole("SuperAdmin");

            string query = @"
        SELECT
            BIN_TO_UUID(rr.request_id, 1) AS RequestId,
            BIN_TO_UUID(rr.user_id, 1) AS UserId,
            u.username AS Username,
            r.role_name AS RequestedRole,
            rr.request_reason AS Reason,
            rr.requested_at AS RequestedAt
        FROM ROLE_REQUEST rr
        INNER JOIN `USER` u
            ON u.user_id = rr.user_id
        INNER JOIN ROLE r
            ON r.role_id = rr.requested_role_id
        WHERE rr.status = 'Pending'
          AND (@IsSuperAdmin = 1 OR r.role_name <> 'Admin')
        ORDER BY rr.requested_at ASC;";

            List<PendingRoleRequestResponse> requests =
                new List<PendingRoleRequestResponse>();

            try
            {
                using (MySqlConnection connection =
                    DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command =
                        new MySqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@IsSuperAdmin",
                            MySqlDbType.Bit).Value = isSuperAdmin;

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                requests.Add(
                                    new PendingRoleRequestResponse
                                    {
                                        RequestId = Guid.Parse(
                                            reader.GetString("RequestId")),

                                        UserId = Guid.Parse(
                                            reader.GetString("UserId")),

                                        Username = reader.GetString("Username"),

                                        RequestedRole =
                                            reader.GetString("RequestedRole"),

                                        Reason = reader.IsDBNull(
                                            reader.GetOrdinal("Reason"))
                                                ? null
                                                : reader.GetString("Reason"),

                                        RequestedAt =
                                            reader.GetDateTime("RequestedAt")
                                    });
                            }
                        }
                    }
                }

                return Ok(requests);
            }
            catch (MySqlException exception)
            {
                Debug.WriteLine(
                    "Database error while retrieving role requests:");
                Debug.WriteLine(exception);

                return InternalServerError();
            }
            catch (Exception exception)
            {
                Debug.WriteLine(
                    "Unexpected error while retrieving role requests:");
                Debug.WriteLine(exception);

                return InternalServerError();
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
        [SwaggerResponse(
            HttpStatusCode.OK,
            "The role request was approved or rejected.")]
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
        public IHttpActionResult Decide(Guid requestId, [FromBody] RoleRequestDecisionRequest request)
        {
            if (request == null)
            {
                return BadRequest("Request body is required.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            string decision = request.Decision.Trim();

            if (String.Equals(
                decision,
                "Approved",
                StringComparison.OrdinalIgnoreCase))
            {
                decision = "Approved";
            }
            else if (String.Equals(
                decision,
                "Rejected",
                StringComparison.OrdinalIgnoreCase))
            {
                decision = "Rejected";
            }
            else
            {
                return BadRequest("Decision must be Approved or Rejected.");
            }

            string reviewerUsername = User.Identity.Name;

            if (String.IsNullOrWhiteSpace(reviewerUsername))
            {
                return Unauthorized();
            }

            bool isSuperAdmin = User.IsInRole("SuperAdmin");

            try
            {
                using (MySqlConnection connection =
                    DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlTransaction transaction =
                        connection.BeginTransaction())
                    {
                        try
                        {
                            string reviewerQuery = @"
                                SELECT BIN_TO_UUID(user_id, 1)
                                FROM `USER`
                                WHERE username = @Username
                                LIMIT 1;";

                            Guid reviewerUserId;

                            using (MySqlCommand command =
                                new MySqlCommand(
                                    reviewerQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@Username",
                                    MySqlDbType.VarChar,
                                    100).Value = reviewerUsername;

                                object reviewerResult =
                                    command.ExecuteScalar();

                                if (reviewerResult == null ||
                                    reviewerResult == DBNull.Value)
                                {
                                    transaction.Rollback();
                                    return Unauthorized();
                                }

                                reviewerUserId = Guid.Parse(
                                    Convert.ToString(reviewerResult));
                            }

                            // Reviewer A’s transaction finds the pending request and locks its row.
                            // Reviewer B’s query has to wait for that row’s lock to be released.
                            // Reviewer A approves or rejects the request and commits.
                            // Reviewer B continues.The request is no longer Pending, so the query finds no matching row.
                            string requestQuery = @"
                                SELECT
                                    BIN_TO_UUID(rr.user_id, 1) AS RequesterUserId,
                                    rr.requested_role_id AS RequestedRoleId,
                                    r.role_name AS RequestedRole
                                FROM ROLE_REQUEST rr
                                INNER JOIN ROLE r
                                    ON r.role_id = rr.requested_role_id
                                WHERE rr.request_id = UUID_TO_BIN(@RequestId, 1)
                                  AND rr.status = 'Pending'
                                FOR UPDATE;";

                            Guid requesterUserId = Guid.Empty;
                            int requestedRoleId = 0;
                            string requestedRole = null;
                            bool requestFound = false;

                            using (MySqlCommand command =
                                new MySqlCommand(
                                    requestQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@RequestId",
                                    MySqlDbType.VarChar,
                                    36).Value = requestId.ToString();

                                using (MySqlDataReader reader =
                                    command.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        requesterUserId = Guid.Parse(
                                            reader.GetString("RequesterUserId"));

                                        requestedRoleId =
                                            reader.GetInt32("RequestedRoleId");

                                        requestedRole =
                                            reader.GetString("RequestedRole");

                                        requestFound = true;
                                    }
                                }
                            }

                            if (!requestFound)
                            {
                                transaction.Rollback();
                                return NotFound();
                            }

                            if (reviewerUserId == requesterUserId)
                            {
                                transaction.Rollback();

                                return StatusCode(
                                    HttpStatusCode.Forbidden);
                            }

                            if (requestedRole == "Admin" && !isSuperAdmin)
                            {
                                transaction.Rollback();

                                return StatusCode(
                                    HttpStatusCode.Forbidden);
                            }

                            if (decision == "Approved")
                            {
                                string grantRoleQuery = @"
                                INSERT IGNORE INTO USER_ROLE
                                    (user_id, role_id)
                                VALUES
                                (
                                    UUID_TO_BIN(@UserId, 1),
                                    @RoleId
                                );";

                                using (MySqlCommand command =
                                    new MySqlCommand(
                                        grantRoleQuery,
                                        connection,
                                        transaction))
                                {
                                    command.Parameters.Add(
                                        "@UserId",
                                        MySqlDbType.VarChar,
                                        36).Value =
                                            requesterUserId.ToString();

                                    command.Parameters.Add(
                                        "@RoleId",
                                        MySqlDbType.Int32).Value =
                                            requestedRoleId;

                                    command.ExecuteNonQuery();
                                }
                            }

                            string updateRequestQuery = @"
                                UPDATE ROLE_REQUEST
                                SET
                                    status = @Status,
                                    reviewed_by = UUID_TO_BIN(@ReviewerId, 1),
                                    reviewed_at = UTC_TIMESTAMP(),
                                    review_note = @ReviewNote
                                WHERE request_id = UUID_TO_BIN(@RequestId, 1)
                                  AND status = 'Pending';";

                            using (MySqlCommand command =
                                new MySqlCommand(
                                    updateRequestQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@Status",
                                    MySqlDbType.VarChar,
                                    20).Value = decision;

                                command.Parameters.Add(
                                    "@ReviewerId",
                                    MySqlDbType.VarChar,
                                    36).Value = reviewerUserId.ToString();

                                command.Parameters.Add(
                                    "@RequestId",
                                    MySqlDbType.VarChar,
                                    36).Value = requestId.ToString();

                                command.Parameters.Add(
                                    "@ReviewNote",
                                    MySqlDbType.Text).Value =
                                        (object)request.ReviewNote
                                        ?? DBNull.Value;

                                int rowsUpdated = command.ExecuteNonQuery();

                                if (rowsUpdated != 1)
                                {
                                    throw new InvalidOperationException(
                                        "The pending role request could not be updated.");
                                }
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                return Ok(new
                {
                    requestId = requestId,
                    decision = decision
                });
            }
            catch (MySqlException exception)
            {
                Debug.WriteLine(
                    "Database error while deciding a role request:");
                Debug.WriteLine(exception);

                return InternalServerError();
            }
            catch (Exception exception)
            {
                Debug.WriteLine(
                    "Unexpected error while deciding a role request:");
                Debug.WriteLine(exception);

                return InternalServerError();
            }
        }
    }
}