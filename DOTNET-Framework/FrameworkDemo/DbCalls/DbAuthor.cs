using FrameworkDemo.Models.DTO;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace FrameworkDemo.DbCalls
{
    public static class DbAuthor
    {
        public static List<dtoAuthor> GetAll()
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

            List<dtoAuthor> authors = new List<dtoAuthor>();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@RoleName", MySqlDbType.VarChar, 50).Value = "Author";
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            authors.Add(new dtoAuthor
                            {
                                UserId = Guid.Parse(reader.GetString("user_id")),
                                Username = reader.GetString("username"),
                                Email = reader.GetString("email"),
                                CreatedAt = reader.GetDateTime("created_at")
                            });
                        }
                    }
                }
            }
            return authors;
        }
    }
}
