
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;

namespace FrameworkDemo.Database
{
    public class PasswordMigration
    {
        private sealed class UserPassword
        {
            public byte[] UserId { get; set; }
            public string Password { get; set; }
        }

        public static void Run()
        {
            List<UserPassword> users =
                new List<UserPassword>();

            using (MySqlConnection connection =
                   DatabaseConnection.Create())
            {
                connection.Open();

                // Step 1: Read all users.
                // The reader must close before executing UPDATE commands.
                string selectQuery =
                    "SELECT user_id, password_hash FROM `USER`;";

                using (MySqlCommand command =
                       new MySqlCommand(selectQuery, connection))
                using (MySqlDataReader reader =
                       command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new UserPassword
                        {
                            UserId = (byte[])reader["user_id"],
                            Password =
                                reader.GetString("password_hash")
                        });
                    }
                }

                // Step 2: Identify passwords that need migration.
                List<UserPassword> pending =
                    new List<UserPassword>();

                Regex bcryptPattern = new Regex(
                    @"^\$2[aby]\$\d{2}\$[./A-Za-z0-9]{53}$");

                foreach (UserPassword user in users)
                {
                    if (bcryptPattern.IsMatch(user.Password))
                    {
                        continue;
                    }

                    pending.Add(user);
                }

                int updatedCount = 0;

                // Step 3: Update all pending passwords atomically.
                using (MySqlTransaction transaction =
                       connection.BeginTransaction())
                {
                    try
                    {
                        foreach (UserPassword user in pending)
                        {
                            string hashedPassword =
                                BCrypt.Net.BCrypt.HashPassword(
                                    user.Password);

                            string updateQuery =
                                @"UPDATE `USER`
                                  SET password_hash = @NewPassword
                                  WHERE user_id = @UserId
                                    AND password_hash = @OldPassword;";

                            using (MySqlCommand command =
                                   new MySqlCommand(
                                       updateQuery,
                                       connection,
                                       transaction))
                            {
                                command.Parameters.Add(
                                    "@NewPassword",
                                    MySqlDbType.VarChar,
                                    255).Value = hashedPassword;

                                command.Parameters.Add(
                                    "@UserId",
                                    MySqlDbType.Binary,
                                    16).Value = user.UserId;

                                command.Parameters.Add(
                                    "@OldPassword",
                                    MySqlDbType.VarChar,
                                    255).Value = user.Password;

                                int affectedRows =
                                    command.ExecuteNonQuery();

                                if (affectedRows != 1)
                                {
                                    throw new InvalidOperationException(
                                        "A password update failed. " +
                                        "The transaction will be rolled back.");
                                }
                            }

                            updatedCount++;
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }

                int skippedCount = users.Count - pending.Count;

                // Report counts only. Never print passwords or hashes.
                Console.WriteLine(
                    "Password migration completed.");

                Console.WriteLine(
                    "Updated: " + updatedCount);

                Console.WriteLine(
                    "Skipped (already BCrypt): " + skippedCount);
            }
        }
    }
}
