using CoreDemoProject.Models.DTO;
using MySqlConnector;

namespace CoreDemoProject.DbCalls;

public interface IDbAuthor
{
    Task<List<dtoAuthor>> GetAllAsync();
}

public sealed class DbAuthor : IDbAuthor
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DbAuthor(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<dtoAuthor>> GetAllAsync()
    {
        const string query = @"
            SELECT
                BIN_TO_UUID(u.user_id, 1) AS user_id,
                u.username,
                u.email,
                u.created_at
            FROM `USER` u
            INNER JOIN USER_ROLE ur ON ur.user_id = u.user_id
            INNER JOIN ROLE r ON r.role_id = ur.role_id
            WHERE r.role_name = @RoleName
            ORDER BY u.created_at DESC;";

        List<dtoAuthor> lstAuthors = new List<dtoAuthor>();

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@RoleName", MySqlDbType.VarChar, 50).Value = "Author";

        await using MySqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lstAuthors.Add(new dtoAuthor
            {
                UserId = Guid.Parse(reader.GetString("user_id")),
                Username = reader.GetString("username"),
                Email = reader.GetString("email"),
                CreatedAt = reader.GetDateTime("created_at")
            });
        }

        return lstAuthors;
    }
}