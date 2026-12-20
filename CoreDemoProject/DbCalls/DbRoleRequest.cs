using CoreDemoProject.Models.DTO;
using CoreDemoProject.Models.POCO;
using MySqlConnector;

namespace CoreDemoProject.DbCalls;

public interface IDbRoleRequest
{
    Task<bool> SubmitAsync(RoleRequest request);
    Task<List<dtoPendingRoleRequestResponse>> GetPendingAsync(bool isSuperAdmin);
    Task<RoleRequestDecisionOutcome> DecideAsync(
        Guid requestId,
        string reviewerUsername,
        bool isSuperAdmin,
        string decision,
        string? reviewNote);
}

public sealed class DbRoleRequest : IDbRoleRequest
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DbRoleRequest(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> SubmitAsync(RoleRequest request)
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

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@RequestId", MySqlDbType.VarChar, 36).Value = request.RequestId.ToString();
        command.Parameters.Add("@RequestedRole", MySqlDbType.VarChar, 50).Value = request.RequestedRole;
        command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = request.Username;
        command.Parameters.Add("@Reason", MySqlDbType.Text).Value = (object?)request.Reason ?? DBNull.Value;

        return await command.ExecuteNonQueryAsync() == 1;
    }

    public async Task<List<dtoPendingRoleRequestResponse>> GetPendingAsync(bool isSuperAdmin)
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

        List<dtoPendingRoleRequestResponse> lstRequests = new List<dtoPendingRoleRequestResponse>();

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@IsSuperAdmin", MySqlDbType.Bit).Value = isSuperAdmin;

        await using MySqlDataReader reader = await command.ExecuteReaderAsync();
        int reasonOrdinal = reader.GetOrdinal("Reason");

        while (await reader.ReadAsync())
        {
            lstRequests.Add(new dtoPendingRoleRequestResponse
            {
                RequestId = Guid.Parse(reader.GetString("RequestId")),
                UserId = Guid.Parse(reader.GetString("UserId")),
                Username = reader.GetString("Username"),
                RequestedRole = reader.GetString("RequestedRole"),
                Reason = reader.IsDBNull(reasonOrdinal) ? null : reader.GetString(reasonOrdinal),
                RequestedAt = reader.GetDateTime("RequestedAt")
            });
        }

        return lstRequests;
    }

    public async Task<RoleRequestDecisionOutcome> DecideAsync(
        Guid requestId,
        string reviewerUsername,
        bool isSuperAdmin,
        string decision,
        string? reviewNote)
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

        RoleRequestDecisionOutcome objOutcome = new RoleRequestDecisionOutcome { Code = "NotFound" };

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlTransaction transaction = await connection.BeginTransactionAsync();
        try
        {
            Guid reviewerId;
            await using (MySqlCommand command = new MySqlCommand(reviewerQuery, connection, transaction))
            {
                command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = reviewerUsername;
                object? result = await command.ExecuteScalarAsync();
                if (result == null || result == DBNull.Value)
                {
                    await transaction.RollbackAsync();
                    objOutcome.Code = "ReviewerNotFound";
                    return objOutcome;
                }
                reviewerId = Guid.Parse(Convert.ToString(result)!);
            }

            Guid requesterId;
            int requestedRoleId;
            string requestedRole;
            await using (MySqlCommand command = new MySqlCommand(requestQuery, connection, transaction))
            {
                command.Parameters.Add("@RequestId", MySqlDbType.VarChar, 36).Value = requestId.ToString();
                await using MySqlDataReader reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    await transaction.RollbackAsync();
                    return objOutcome;
                }

                requesterId = Guid.Parse(reader.GetString("RequesterUserId"));
                requestedRoleId = reader.GetInt32("RequestedRoleId");
                requestedRole = reader.GetString("RequestedRole");
            }

            if (reviewerId == requesterId)
            {
                await transaction.RollbackAsync();
                objOutcome.Code = "SelfReview";
                return objOutcome;
            }

            if (requestedRole == "Admin" && !isSuperAdmin)
            {
                await transaction.RollbackAsync();
                objOutcome.Code = "AdminRequestForbidden";
                return objOutcome;
            }

            if (decision == "Approved")
            {
                await using MySqlCommand grantCmd = new MySqlCommand(grantRoleQuery, connection, transaction);
                grantCmd.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = requesterId.ToString();
                grantCmd.Parameters.Add("@RoleId", MySqlDbType.Int32).Value = requestedRoleId;
                await grantCmd.ExecuteNonQueryAsync();
            }

            await using (MySqlCommand updateCmd = new MySqlCommand(updateRequestQuery, connection, transaction))
            {
                updateCmd.Parameters.Add("@Status", MySqlDbType.VarChar, 20).Value = decision;
                updateCmd.Parameters.Add("@ReviewerId", MySqlDbType.VarChar, 36).Value = reviewerId.ToString();
                updateCmd.Parameters.Add("@RequestId", MySqlDbType.VarChar, 36).Value = requestId.ToString();
                updateCmd.Parameters.Add("@ReviewNote", MySqlDbType.Text).Value = (object?)reviewNote ?? DBNull.Value;
                if (await updateCmd.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException("The pending role request could not be updated.");
            }

            await transaction.CommitAsync();
            objOutcome.Code = "Success";
            objOutcome.Decision = decision;
            return objOutcome;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}