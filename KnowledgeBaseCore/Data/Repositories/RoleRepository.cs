using System.Data;
using ServiceStack.Data;
using ServiceStack.OrmLite;
using System.Collections.Generic;
using KnowledgeBaseCore.Data.Models;

/*
The constructor receives the registered factory through dependency injection and stores it in _dbConnectionFactory. 
OpenDbConnection() opens a database connection for operations.
Select<RoleRecord>() asks OrmLite to read the rows from the mapped ROLE table and return them as a list.
The using declaration disposes the connection when GetAll() ends, including when an error occurs. The List<RoleRecord> result has already been provided by then. 
*/

namespace KnowledgeBaseCore.Data.Repositories
{
    public sealed class RoleRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory;

        public RoleRepository(IDbConnectionFactory dbConnectionFactory)
        {
            _dbConnectionFactory = dbConnectionFactory;
        }

        public List<RoleRecord> GetAll()
        {
            using IDbConnection dbConnection = _dbConnectionFactory.OpenDbConnection();

            return dbConnection.Select<RoleRecord>();
        }

        public RoleRecord? GetByName(string roleName)
        {
            using IDbConnection dbConnection =
                _dbConnectionFactory.OpenDbConnection();

            return dbConnection.Single<RoleRecord>(
                role => role.RoleName == roleName);
        }
    }
}