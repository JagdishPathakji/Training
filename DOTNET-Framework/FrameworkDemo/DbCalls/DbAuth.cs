using FrameworkDemo.Models.POCO;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace FrameworkDemo.DbCalls
{
    public static class DbAuth
    {
        public static string RegisterUser(Guid userId, string username,
            string email, string passwordHash, string roleName)
        {
            const string duplicateQuery = @"
                SELECT
                    EXISTS(SELECT 1 FROM `USER` WHERE username = @Username) AS UsernameExists,
                    EXISTS(SELECT 1 FROM `USER` WHERE email = @Email) AS EmailExists;";
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                bool usernameExists;
                bool emailExists;
                // Check the username and email before starting the insert transaction.
                using (MySqlCommand command = new MySqlCommand(duplicateQuery, connection))
                {
                    command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                    command.Parameters.Add("@Email", MySqlDbType.VarChar, 255).Value = email;
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                            throw new InvalidOperationException("Could not check for duplicate account details.");
                        usernameExists = reader.GetBoolean("UsernameExists");
                        emailExists = reader.GetBoolean("EmailExists");
                    }
                }

                if (usernameExists && emailExists)
                    return "Username and email are already registered.";
                if (usernameExists)
                    return "Username is already taken.";
                if (emailExists)
                    return "Email is already registered.";

                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        int roleId;
                        // Resolve the allowed public role before inserting the user.
                        using (MySqlCommand command = new MySqlCommand(
                            "SELECT role_id FROM ROLE WHERE role_name = @RoleName;", connection, transaction))
                        {
                            command.Parameters.Add("@RoleName", MySqlDbType.VarChar, 50).Value = roleName;
                            object result = command.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                                throw new InvalidOperationException("The requested role is missing from ROLE.");
                            roleId = Convert.ToInt32(result);
                        }

                        // Insert the user and role assignment in the same transaction.
                        using (MySqlCommand command = new MySqlCommand(@"
                            INSERT INTO `USER` (user_id, username, email, password_hash)
                            VALUES (UUID_TO_BIN(@UserId, 1), @Username, @Email, @PasswordHash);", connection, transaction))
                        {
                            command.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = userId.ToString();
                            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                            command.Parameters.Add("@Email", MySqlDbType.VarChar, 255).Value = email;
                            command.Parameters.Add("@PasswordHash", MySqlDbType.VarChar, 255).Value = passwordHash;
                            command.ExecuteNonQuery();
                        }

                        // The transaction commits both rows together or rolls both back.
                        using (MySqlCommand command = new MySqlCommand(@"
                            INSERT INTO USER_ROLE (user_id, role_id)
                            VALUES (UUID_TO_BIN(@UserId, 1), @RoleId);", connection, transaction))
                        {
                            command.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = userId.ToString();
                            command.Parameters.Add("@RoleId", MySqlDbType.Int32).Value = roleId;
                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                        return null;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public static UserAccount GetAccountByIdentifier(string identifier)
        {
            const string userQuery = @"
                SELECT BIN_TO_UUID(user_id, 1) AS UserId,
                       username, email, password_hash
                FROM `USER`
                WHERE username = @Identifier OR email = @Identifier
                LIMIT 1;";
            UserAccount account;
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(userQuery, connection))
                {
                    command.Parameters.Add("@Identifier", MySqlDbType.VarChar, 255).Value = identifier;
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;
                        account = new UserAccount
                        {
                            UserId = Guid.Parse(reader.GetString("UserId")),
                            Username = reader.GetString("username"),
                            Email = reader.GetString("email"),
                            PasswordHash = reader.GetString("password_hash")
                        };
                    }
                }

                const string rolesQuery = @"
                    SELECT r.role_name
                    FROM USER_ROLE ur
                    INNER JOIN ROLE r ON r.role_id = ur.role_id
                    WHERE ur.user_id = UUID_TO_BIN(@UserId, 1);";
                using (MySqlCommand command = new MySqlCommand(rolesQuery, connection))
                {
                    command.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = account.UserId.ToString();
                    using (MySqlDataReader reader = command.ExecuteReader())
                        while (reader.Read()) account.Roles.Add(reader.GetString("role_name"));
                }
            }
            return account;
        }

        public static UserAccount GetAccountById(
            Guid userId,
            MySqlConnection connection,
            MySqlTransaction transaction)
        {
            const string userQuery = @"
                SELECT BIN_TO_UUID(user_id, 1) AS UserId,
                       username, email
                FROM `USER`
                WHERE user_id = UUID_TO_BIN(@UserId, 1);";

            UserAccount account;

            using (MySqlCommand command =
                new MySqlCommand(userQuery, connection, transaction))
            {
                command.Parameters.Add(
                    "@UserId", MySqlDbType.VarChar, 36)
                    .Value = userId.ToString();

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        return null;

                    account = new UserAccount
                    {
                        UserId = Guid.Parse(reader.GetString("UserId")),
                        Username = reader.GetString("username"),
                        Email = reader.GetString("email")
                    };
                }
            }

            const string rolesQuery = @"
                SELECT r.role_name
                FROM USER_ROLE ur
                INNER JOIN ROLE r ON r.role_id = ur.role_id
                WHERE ur.user_id = UUID_TO_BIN(@UserId, 1);";

            using (MySqlCommand command =
                new MySqlCommand(rolesQuery, connection, transaction))
            {
                command.Parameters.Add(
                    "@UserId", MySqlDbType.VarChar, 36)
                    .Value = userId.ToString();

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        account.Roles.Add(reader.GetString("role_name"));
                    }
                }
            }

            return account;
        }
    }
}
