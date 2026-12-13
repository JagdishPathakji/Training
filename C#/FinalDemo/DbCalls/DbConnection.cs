using MySql.Data.MySqlClient;

namespace FinalDemo.DbCalls;

// static because it has no per-object data to store.
public static class DbConnection
{
    private const string ConnectionStringVariable =
        "KNOWLEDGE_BASE_CONNECTION_STRING";

    public static MySqlConnection Create()
    {
        string? connectionString =
            Environment.GetEnvironmentVariable(
                ConnectionStringVariable);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Set {ConnectionStringVariable} first.");
        }

        MySqlConnectionStringBuilder objBuilder =
            new MySqlConnectionStringBuilder(connectionString);

        if (!string.Equals(
                objBuilder.Database,
                "knowledge_base",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The connection string must use the knowledge_base database.");
        }

        return new MySqlConnection(objBuilder.ConnectionString);
    }
}