using FrameworkDemo.Models.DTO;
using FrameworkDemo.Models.POCO;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace FrameworkDemo.DbCalls
{
    public static class DbRoleRequest
    {
        public static bool Submit(RoleRequest request)
        {
            const string query = @"
                INSERT INTO ROLE_REQUEST
                    (request_id, user_id, requested_role_id, request_reason)
                SELECT UUID_TO_BIN(@RequestId, 1), u.user_id, r.role_id, @Reason
                FROM `USER` u
                INNER JOIN ROLE r ON r.role_name = @RequestedRole
                WHERE u.username = @Username
                  AND NOT EXISTS (
                      SELECT 1 FROM USER_ROLE ur
                      WHERE ur.user_id = u.user_id AND ur.role_id = r.role_id)
                  AND NOT EXISTS (
                      SELECT 1 FROM ROLE_REQUEST existing
                      WHERE existing.user_id = u.user_id
                        AND existing.requested_role_id = r.role_id
                        AND existing.status = 'Pending');";
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@RequestId", MySqlDbType.VarChar, 36).Value = request.RequestId.ToString();
                    command.Parameters.Add("@RequestedRole", MySqlDbType.VarChar, 50).Value = request.RequestedRole;
                    command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = request.Username;
                    command.Parameters.Add("@Reason", MySqlDbType.Text).Value = (object)request.Reason ?? DBNull.Value;
                    return command.ExecuteNonQuery() == 1;
                }
            }
        }

        public static List<dtoPendingRoleRequestResponse> GetPending(bool isSuperAdmin)
        {
            const string query = @"
                SELECT BIN_TO_UUID(rr.request_id, 1) AS RequestId,
                       BIN_TO_UUID(rr.user_id, 1) AS UserId,
                       u.username AS Username,
                       r.role_name AS RequestedRole,
                       rr.request_reason AS Reason,
                       rr.requested_at AS RequestedAt
                FROM ROLE_REQUEST rr
                INNER JOIN `USER` u ON u.user_id = rr.user_id
                INNER JOIN ROLE r ON r.role_id = rr.requested_role_id
                WHERE rr.status = 'Pending'
                  AND (@IsSuperAdmin = 1 OR r.role_name <> 'Admin')
                ORDER BY rr.requested_at ASC;";
            List<dtoPendingRoleRequestResponse> requests = new List<dtoPendingRoleRequestResponse>();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@IsSuperAdmin", MySqlDbType.Bit).Value = isSuperAdmin;
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int reasonOrdinal = reader.GetOrdinal("Reason");
                            requests.Add(new dtoPendingRoleRequestResponse
                            {
                                RequestId = Guid.Parse(reader.GetString("RequestId")),
                                UserId = Guid.Parse(reader.GetString("UserId")),
                                Username = reader.GetString("Username"),
                                RequestedRole = reader.GetString("RequestedRole"),
                                Reason = reader.IsDBNull(reasonOrdinal) ? null : reader.GetString(reasonOrdinal),
                                RequestedAt = reader.GetDateTime("RequestedAt")
                            });
                        }
                    }
                }
            }
            return requests;
        }

        public static RoleRequestDecisionOutcome Decide(Guid requestId,
            string reviewerUsername, bool isSuperAdmin, string decision, string reviewNote)
        {
            const string reviewerQuery = @"
                SELECT BIN_TO_UUID(user_id, 1) FROM `USER`
                WHERE username = @Username LIMIT 1;";
            const string requestQuery = @"
                SELECT BIN_TO_UUID(rr.user_id, 1) AS RequesterUserId,
                       rr.requested_role_id AS RequestedRoleId,
                       r.role_name AS RequestedRole
                FROM ROLE_REQUEST rr
                INNER JOIN ROLE r ON r.role_id = rr.requested_role_id
                WHERE rr.request_id = UUID_TO_BIN(@RequestId, 1)
                  AND rr.status = 'Pending'
                FOR UPDATE;";
            const string grantRoleQuery = @"
                INSERT IGNORE INTO USER_ROLE (user_id, role_id)
                VALUES (UUID_TO_BIN(@UserId, 1), @RoleId);";
            const string updateRequestQuery = @"
                UPDATE ROLE_REQUEST
                SET status = @Status,
                    reviewed_by = UUID_TO_BIN(@ReviewerId, 1),
                    reviewed_at = UTC_TIMESTAMP(),
                    review_note = @ReviewNote
                WHERE request_id = UUID_TO_BIN(@RequestId, 1)
                  AND status = 'Pending';";

            RoleRequestDecisionOutcome outcome = new RoleRequestDecisionOutcome { Code = "NotFound" };
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // The request row is locked until this transaction commits or rolls back.
                        // If another reviewer is deciding the same request, their query waits.
                        Guid reviewerId;
                        using (MySqlCommand command = new MySqlCommand(reviewerQuery, connection, transaction))
                        {
                            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = reviewerUsername;
                            object result = command.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                            {
                                transaction.Rollback();
                                outcome.Code = "ReviewerNotFound";
                                return outcome;
                            }
                            reviewerId = Guid.Parse(Convert.ToString(result));
                        }

                        Guid requesterId;
                        int requestedRoleId;
                        string requestedRole;
                        using (MySqlCommand command = new MySqlCommand(requestQuery, connection, transaction))
                        {
                            command.Parameters.Add("@RequestId", MySqlDbType.VarChar, 36).Value = requestId.ToString();
                            using (MySqlDataReader reader = command.ExecuteReader())
                            {
                                if (!reader.Read())
                                {
                                    transaction.Rollback();
                                    return outcome;
                                }
                                requesterId = Guid.Parse(reader.GetString("RequesterUserId"));
                                requestedRoleId = reader.GetInt32("RequestedRoleId");
                                requestedRole = reader.GetString("RequestedRole");
                            }
                        }

                        if (reviewerId == requesterId)
                        {
                            transaction.Rollback();
                            outcome.Code = "SelfReview";
                            return outcome;
                        }
                        if (requestedRole == "Admin" && !isSuperAdmin)
                        {
                            transaction.Rollback();
                            outcome.Code = "AdminRequestForbidden";
                            return outcome;
                        }

                        if (decision == "Approved")
                        {
                            using (MySqlCommand command = new MySqlCommand(grantRoleQuery, connection, transaction))
                            {
                                command.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = requesterId.ToString();
                                command.Parameters.Add("@RoleId", MySqlDbType.Int32).Value = requestedRoleId;
                                command.ExecuteNonQuery();
                            }
                        }

                        using (MySqlCommand command = new MySqlCommand(updateRequestQuery, connection, transaction))
                        {
                            command.Parameters.Add("@Status", MySqlDbType.VarChar, 20).Value = decision;
                            command.Parameters.Add("@ReviewerId", MySqlDbType.VarChar, 36).Value = reviewerId.ToString();
                            command.Parameters.Add("@RequestId", MySqlDbType.VarChar, 36).Value = requestId.ToString();
                            command.Parameters.Add("@ReviewNote", MySqlDbType.Text).Value = (object)reviewNote ?? DBNull.Value;
                            if (command.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The pending role request could not be updated.");
                        }
                        transaction.Commit();
                        outcome.Code = "Success";
                        outcome.Decision = decision;
                        return outcome;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
