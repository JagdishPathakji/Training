using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using MySql.Data.MySqlClient;

namespace FrameworkDemo.Database
{
    public class DatabaseConnectionTest
    {
        public static void Run()
        {
            using (MySqlConnection connection = DatabaseConnection.Create())
            {
                try
                {
                    connection.Open();

                    using (MySqlCommand command = new MySqlCommand("SELECT DATABASE()", connection))
                    {
                        string databaseName = command.ExecuteScalar().ToString();
                        Console.WriteLine($"Connected to database: {databaseName}");
                    }
        
                }
                catch(Exception ex)
                {
                    Console.WriteLine(ex);
                }
            }
        }
    }
}