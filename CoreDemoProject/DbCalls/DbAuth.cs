using CoreDemoProject.Models.POCO;
using MySqlConnector;

namespace CoreDemoProject.DbCalls;

/// <summary>
/// Data access contract for user registration and login lookup in MySQL.
/// </summary>
public interface IDbAuth
{
    Task<string?> RegisterUserAsync(
        Guid userId,
        string username,
        string email,
        string passwordHash,
        string roleName);

    Task<UserAccount?> GetAccountByIdentifierAsync(string identifier);
}

public sealed class DbAuth : IDbAuth
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DbAuth(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<string?> RegisterUserAsync(
        Guid userId,
        string username,
        string email,
        string passwordHash,
        string roleName)
    {
        const string duplicateQuery = @"
            SELECT
                EXISTS(SELECT 1 FROM `USER` WHERE username = @Username) AS UsernameExists,
                EXISTS(SELECT 1 FROM `USER` WHERE email = @Email) AS EmailExists;";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        bool usernameExists;
        bool emailExists;

        await using (MySqlCommand command = new MySqlCommand(duplicateQuery, connection))
        {
            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
            command.Parameters.Add("@Email", MySqlDbType.VarChar, 255).Value = email;

            await using MySqlDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                throw new InvalidOperationException("Could not check for duplicate account details.");

            usernameExists = reader.GetBoolean("UsernameExists");
            emailExists = reader.GetBoolean("EmailExists");
        }

        if (usernameExists && emailExists)
            return "Username and email are already registered.";
        if (usernameExists)
            return "Username is already taken.";
        if (emailExists)
            return "Email is already registered.";

        await using MySqlTransaction transaction = await connection.BeginTransactionAsync();
        try
        {
            int roleId;
            await using (MySqlCommand roleCmd = new MySqlCommand(
                "SELECT role_id FROM ROLE WHERE role_name = @RoleName;", connection, transaction))
            {
                roleCmd.Parameters.Add("@RoleName", MySqlDbType.VarChar, 50).Value = roleName;
                object? result = await roleCmd.ExecuteScalarAsync();
                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException("The requested role is missing from ROLE.");

                roleId = Convert.ToInt32(result);
            }

            await using (MySqlCommand userCmd = new MySqlCommand(@"
                INSERT INTO `USER` (user_id, username, email, password_hash)
                VALUES (UUID_TO_BIN(@UserId, 1), @Username, @Email, @PasswordHash);", connection, transaction))
            {
                userCmd.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = userId.ToString();
                userCmd.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                userCmd.Parameters.Add("@Email", MySqlDbType.VarChar, 255).Value = email;
                userCmd.Parameters.Add("@PasswordHash", MySqlDbType.VarChar, 255).Value = passwordHash;
                await userCmd.ExecuteNonQueryAsync();
            }

            await using (MySqlCommand userRoleCmd = new MySqlCommand(@"
                INSERT INTO USER_ROLE (user_id, role_id)
                VALUES (UUID_TO_BIN(@UserId, 1), @RoleId);", connection, transaction))
            {
                userRoleCmd.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = userId.ToString();
                userRoleCmd.Parameters.Add("@RoleId", MySqlDbType.Int32).Value = roleId;
                await userRoleCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return null;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<UserAccount?> GetAccountByIdentifierAsync(string identifier)
    {
        const string userQuery = @"
            SELECT BIN_TO_UUID(user_id, 1) AS UserId,
                   username, email, password_hash
            FROM `USER`
            WHERE username = @Identifier OR email = @Identifier
            LIMIT 1;";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        UserAccount? objAccount = null;
        await using (MySqlCommand command = new MySqlCommand(userQuery, connection))
        {
            command.Parameters.Add("@Identifier", MySqlDbType.VarChar, 255).Value = identifier;
            await using MySqlDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            objAccount = new UserAccount
            {
                UserId = Guid.Parse(reader.GetString("UserId")),
                Username = reader.GetString("username"),
                Email = reader.GetString("email"),
                PasswordHash = reader.GetString("password_hash")
            };
        }

        const string rolesQuery = @"
            SELECT r.role_name
            FROM USER_ROLE ur
            INNER JOIN ROLE r ON r.role_id = ur.role_id
            WHERE ur.user_id = UUID_TO_BIN(@UserId, 1);";

        await using (MySqlCommand roleCmd = new MySqlCommand(rolesQuery, connection))
        {
            roleCmd.Parameters.Add("@UserId", MySqlDbType.VarChar, 36).Value = objAccount.UserId.ToString();
            await using MySqlDataReader reader = await roleCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                objAccount.Roles.Add(reader.GetString("role_name"));
            }
        }

        return objAccount;
    }
}

/*
why use @ ?
    lets you write a SQL query neatly across multiple lines without needing "SELECT ..." + "FROM ..." string concatenation

why table names are inside `` ?
    Treat USER as my table name, not the built-in SQL keyword.

What does if (!await reader.ReadAsync()) return null; mean & why is it needed ?
    ExecuteReaderAsync() opens the result set, but starts before row 1.
    await reader.ReadAsync() moves to the next row:
        true → a row exists (now you can safely call reader.GetString(...)).
        false → 0 rows matched (user doesn't exist!).
*/