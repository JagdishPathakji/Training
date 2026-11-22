using MySql.Data.MySqlClient;

namespace DotNetCore.Data
{
    public sealed class MySqlConnectionFactory
    {
        private readonly string _connectionString;

        public MySqlConnectionFactory(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("KnowledgeBase")
                ?? throw new InvalidOperationException(
                    "Missing configuration: ConnectionStrings:KnowledgeBase");
        }

        public MySqlConnection CreateConnection()
        {
            return new MySqlConnection(_connectionString);
        }
    }
}
