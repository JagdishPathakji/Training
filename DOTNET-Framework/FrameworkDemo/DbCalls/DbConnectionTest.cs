using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using MySql.Data.MySqlClient;

namespace FrameworkDemo.DbCalls
{
    public class DbConnectionTest
    {
        public static string Run()
        {
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand("SELECT DATABASE()", connection))
                {
                    return Convert.ToString(command.ExecuteScalar());
                }
            }
        }
    }
}
