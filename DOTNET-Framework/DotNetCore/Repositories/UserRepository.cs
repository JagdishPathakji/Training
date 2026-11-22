using DotNetCore.Data;
using DotNetCore.Models;
using MySql.Data.MySqlClient;

namespace DotNetCore.Repositories
{
    public sealed class UserRepository : IUserRepository
    {
        private readonly MySqlConnectionFactory _connectionFactory;

        public UserRepository(MySqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public UserAccount? FindByUsername(string username)
        {
            const string sql = """
                SELECT BIN_TO_UUID(u.user_id, 1) AS user_id,
                       u.username,
                       u.password_hash,
                       r.role_name
                FROM `user` AS u
                LEFT JOIN user_role AS ur ON ur.user_id = u.user_id
                LEFT JOIN `role` AS r ON r.role_id = ur.role_id
                WHERE u.username = @username
                ORDER BY r.role_name;
                """;

            using MySqlConnection connection = _connectionFactory.CreateConnection();
            connection.Open();

            using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.Add("@username", MySqlDbType.VarChar).Value = username;

            using MySqlDataReader reader = command.ExecuteReader();

            UserAccount? account = null;
            List<string> roles = new List<string>();
            int userIdOrdinal = reader.GetOrdinal("user_id");
            int usernameOrdinal = reader.GetOrdinal("username");
            int passwordHashOrdinal = reader.GetOrdinal("password_hash");
            int roleNameOrdinal = reader.GetOrdinal("role_name");

            while (reader.Read())
            {
                account ??= new UserAccount
                {
                    UserId = reader.GetString(userIdOrdinal),
                    Username = reader.GetString(usernameOrdinal),
                    PasswordHash = reader.GetString(passwordHashOrdinal)
                };

                if (!reader.IsDBNull(roleNameOrdinal))
                {
                    roles.Add(reader.GetString(roleNameOrdinal));
                }
            }

            return account is null
                ? null
                : new UserAccount
                {
                    UserId = account.UserId,
                    Username = account.Username,
                    PasswordHash = account.PasswordHash,
                    Roles = roles
                };
        }
    }
}
