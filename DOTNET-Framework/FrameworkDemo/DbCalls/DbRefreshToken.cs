using FrameworkDemo.Models.POCO;
using MySql.Data.MySqlClient;
using System;

namespace FrameworkDemo.DbCalls
{
    public static class DbRefreshToken
    {
        public static int Insert(RefreshToken token)
        {
            const string query = @"
                INSERT INTO REFRESH_TOKEN
                    (user_id, family_id, token_hash, expires_at)
                VALUES
                    (UUID_TO_BIN(@UserId, 1),
                     UUID_TO_BIN(@FamilyId, 1),
                     @TokenHash,
                     @ExpiresAt);";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();

                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@UserId", MySqlDbType.VarChar, 36)
                        .Value = token.UserId.ToString();

                    command.Parameters.Add(
                        "@FamilyId", MySqlDbType.VarChar, 36)
                        .Value = token.FamilyId.ToString();

                    command.Parameters.Add(
                        "@TokenHash", MySqlDbType.VarChar, 44)
                        .Value = token.TokenHash;

                    command.Parameters.Add(
                        "@ExpiresAt", MySqlDbType.DateTime)
                        .Value = token.ExpiresAt;

                    command.ExecuteNonQuery();

                    //checked makes C# verify that the value fits inside an int.
                    //    -LastInsertedId returns a long.
                    //    - Your token_id uses an int.
                    //    - An int can hold up to 2,147,483,647.
                    // Without checked, an unchecked conversion can silently produce an incorrect number.
                    return checked((int)command.LastInsertedId);
                }
            }
        }

        public static RefreshToken GetByHashForUpdate(
            string tokenHash,
            MySqlConnection connection,
            MySqlTransaction transaction)
        {
            const string query = @"
                SELECT
                    token_id,
                    BIN_TO_UUID(user_id, 1) AS UserId,
                    BIN_TO_UUID(family_id, 1) AS FamilyId,
                    token_hash,
                    created_at,
                    expires_at,
                    revoked_at,
                    replaced_by_token_id
                FROM REFRESH_TOKEN
                WHERE token_hash = @TokenHash
                FOR UPDATE;";

            using (MySqlCommand command =
                new MySqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(
                    "@TokenHash", MySqlDbType.VarChar, 44)
                    .Value = tokenHash;

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        return null;

                    return new RefreshToken
                    {
                        TokenId = reader.GetInt32("token_id"),

                        UserId = Guid.Parse(
                            reader.GetString("UserId")),

                        FamilyId = Guid.Parse(
                            reader.GetString("FamilyId")),

                        TokenHash = reader.GetString("token_hash"),

                        // This tells C# treat this existing date and time as UTC.
                        // Suppose MySQL returns
                        // 10:00 AM
                        // Kind = Unspecified
                        // After SpecifyKind()
                        // 10:00 AM
                        // Kind = Utc
                        CreatedAt = DateTime.SpecifyKind(
                            reader.GetDateTime("created_at"), DateTimeKind.Utc),

                        ExpiresAt = DateTime.SpecifyKind(
                            reader.GetDateTime("expires_at"), DateTimeKind.Utc),

                        RevokedAt = reader["revoked_at"] == DBNull.Value
                            ? (DateTime?)null
                            : DateTime.SpecifyKind(
                                reader.GetDateTime("revoked_at"), DateTimeKind.Utc),

                        ReplacedByTokenId =
                            reader["replaced_by_token_id"] == DBNull.Value
                            ? (int?)null
                            : reader.GetInt32("replaced_by_token_id")
                    };
                }
            }
        }

        public static int Insert(
            RefreshToken token,
            MySqlConnection connection,
            MySqlTransaction transaction)
        {
            const string query = @"
                INSERT INTO REFRESH_TOKEN
                    (user_id, family_id, token_hash, expires_at)
                VALUES
                    (UUID_TO_BIN(@UserId, 1),
                     UUID_TO_BIN(@FamilyId, 1),
                     @TokenHash,
                     @ExpiresAt);";

            using (MySqlCommand command =
                new MySqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(
                    "@UserId", MySqlDbType.VarChar, 36)
                    .Value = token.UserId.ToString();

                command.Parameters.Add(
                    "@FamilyId", MySqlDbType.VarChar, 36)
                    .Value = token.FamilyId.ToString();

                command.Parameters.Add(
                    "@TokenHash", MySqlDbType.VarChar, 44)
                    .Value = token.TokenHash;

                command.Parameters.Add(
                    "@ExpiresAt", MySqlDbType.DateTime)
                    .Value = token.ExpiresAt;

                command.ExecuteNonQuery();

                return checked((int)command.LastInsertedId);
            }
        }

        public static bool RevokeAndReplace(
            int oldTokenId,
            int newTokenId,
            MySqlConnection connection,
            MySqlTransaction transaction)
        {
            const string query = @"
                UPDATE REFRESH_TOKEN
                SET revoked_at = UTC_TIMESTAMP(6),
                    replaced_by_token_id = @NewTokenId
                WHERE token_id = @OldTokenId
                  AND revoked_at IS NULL;";

            using (MySqlCommand command =
                new MySqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(
                    "@OldTokenId", MySqlDbType.Int32)
                    .Value = oldTokenId;

                command.Parameters.Add(
                    "@NewTokenId", MySqlDbType.Int32)
                    .Value = newTokenId;

                return command.ExecuteNonQuery() == 1;
            }
        }

        public static int RevokeFamily(
            Guid familyId,
            MySqlConnection connection,
            MySqlTransaction transaction)
        {
            const string query = @"
            UPDATE REFRESH_TOKEN
            SET revoked_at = UTC_TIMESTAMP(6)
            WHERE family_id = UUID_TO_BIN(@FamilyId, 1)
              AND revoked_at IS NULL;";

            using (MySqlCommand command =
                new MySqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(
                    "@FamilyId", MySqlDbType.VarChar, 36)
                    .Value = familyId.ToString();

                return command.ExecuteNonQuery();
            }
        }



    }
}