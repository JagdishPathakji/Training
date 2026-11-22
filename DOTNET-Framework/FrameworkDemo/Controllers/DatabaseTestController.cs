using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using MySql.Data.MySqlClient;
using FrameworkDemo.Database;

namespace FrameworkDemo.Controllers
{
    public class DatabaseTestController : ApiController
    {
        [HttpGet]
        [Route("api/database-test")]
        public IHttpActionResult TestConnection()
        {
            try
            {
                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command = new MySqlCommand("SELECT DATABASE()", connection))
                    {
                        string databaseName = command.ExecuteScalar().ToString();
                        return Ok(new
                        {
                            Connected = true,
                            Database = databaseName
                        });
                    }
                }
            }
            catch(Exception exception)
            {
                return InternalServerError(exception);
            }
        }
    }
}