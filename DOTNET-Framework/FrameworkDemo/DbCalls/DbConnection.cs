using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace FrameworkDemo.DbCalls
{
    public class DbConnection
    {
        public static MySqlConnection Create()
        {
            ConnectionStringSettings settings =
                ConfigurationManager.ConnectionStrings["KnowledgeBase"];

            if(settings == null ||
                string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                throw new ConfigurationErrorsException(
                    "Connection string 'KnowledgeBase' is missing from Web.config.");
            }

            return new MySqlConnection(settings.ConnectionString);
        }
    }
}
