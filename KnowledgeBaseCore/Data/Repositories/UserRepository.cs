using System.Data;
using KnowledgeBaseCore.Data.Models;
using ServiceStack.Data;
using ServiceStack.OrmLite;

namespace KnowledgeBaseCore.Data.Repositories;

public sealed class UserRepository
{
    private readonly IDbConnectionFactory _dbConnectionFactory;

    public UserRepository(IDbConnectionFactory dbConnectionFactory)
    {
        _dbConnectionFactory = dbConnectionFactory;
    }

    public UserRecord? GetByUsername(string username)
    {
        using IDbConnection dbConnection =
            _dbConnectionFactory.OpenDbConnection();

        return dbConnection.Single<UserRecord>(
            user => user.Username == username);
    }

    public List<RoleRecord> GetRolesForUser(byte[] userId)
    {
        using IDbConnection dbConnection =
            _dbConnectionFactory.OpenDbConnection();

        const string sql = """
        SELECT r.`role_id`, r.`role_name`
            FROM `ROLE` AS r
        INNER JOIN `USER_ROLE` AS ur
            ON ur.`role_id` = r.`role_id`
        WHERE ur.`user_id` = @UserId;
        """;

        return dbConnection.Select<RoleRecord>(
            sql,
            new { UserId = userId });
    }

    /*
    InsertOnly inserts only the listed columns. That leaves user_id and created_at out of the statement so MySQL can apply their defaults. Then we retrieve the inserted row by username, which is unique, to get the database-generated binary user_id. OrmLite documents InsertOnly for using defaults from the existing table schema.OrmLite insert APIs

    The transaction covers both database changes: the USER insert and the USER_ROLE insert. Commit() saves both; if an operation throws, Rollback() undoes the transaction.OrmLite transactions

    The user passed into this method must already contain a hashed PasswordHash 
    */

    /*
    IDbConnection Interface:
    - IDbConnection represents a connection to the database: an open session through which your code can send SQL commands and receive results.
    - The factory is responsible for creating the connection with the configured MySQL provider and connection string. The repository then uses dbConnection to run database operations.
    
    IDbTransaction Interface:
    - IDbTransaction represents a group of database operations that should be treated as one unit.
    - This line starts the transaction:
        using IDbTransaction transaction = dbConnection.OpenTransaction();
    - The transaction is opened on dbConnection. That relationship is the key: the transaction belongs to that connection.
    - When OrmLite creates database commands through a connection that has an active transaction, it associates those commands with that transaction. You don’t have to pass the transaction object to each call.

    - Conceptually:
    Open connection
    └── Start transaction on that connection
          ├── Insert USER row
          ├── Read the inserted USER row
          └── Insert USER_ROLE row
    └── Commit or rollback the transaction
    Dispose connection
    - The transaction variable still matters: it lets your code explicitly commit or roll back the group.
    
    */
    public UserRecord CreateUser(UserRecord user, int roleId)
    {
        using IDbConnection dbConnection =
            _dbConnectionFactory.OpenDbConnection();

        using IDbTransaction transaction =
            dbConnection.OpenTransaction();

        try
        {
            dbConnection.InsertOnly(
                user,
                userRecord => new
                {
                    userRecord.Username,
                    userRecord.Email,
                    userRecord.PasswordHash,
                    userRecord.Bio
                });

            UserRecord? createdUser =
                dbConnection.Single<UserRecord>(
                    userRecord => userRecord.Username == user.Username);

            if (createdUser is null)
            {
                throw new InvalidOperationException(
                    "The user was inserted but could not be retrieved.");
            }

            const string insertUserRoleSql = """
            INSERT INTO 
                `USER_ROLE` 
            (`user_id`, `role_id`)
                VALUES 
            (@UserId, @RoleId);
            """;

            dbConnection.ExecuteSql(
                insertUserRoleSql,
                new
                {
                    UserId = createdUser.UserId,
                    RoleId = roleId
                });

            transaction.Commit();

            return createdUser;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}