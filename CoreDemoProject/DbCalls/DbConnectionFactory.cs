using CoreDemoProject.Options;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace CoreDemoProject.DbCalls;

/// <summary>
/// Creates MySQL connections using validated application configuration.
/// </summary>
public interface IDbConnectionFactory
{
    MySqlConnection Create();
}

public sealed class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(IOptions<DatabaseOptions> options)
    {
        _connectionString = options.Value.KnowledgeBase;
    }

    public MySqlConnection Create()
    {
        // Return an unopened connection; callers open & dispose it per DB operation.
        return new MySqlConnection(_connectionString);
    }
}