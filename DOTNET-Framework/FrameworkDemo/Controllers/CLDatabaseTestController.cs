using System;
using System.Web.Http;
using FrameworkDemo.BusinessLogic;
using FrameworkDemo.Helpers;

namespace FrameworkDemo.Controllers
{
    public class CLDatabaseTestController : ApiController
    {
        [HttpGet]
        [Route("api/database-test")]
        public IHttpActionResult TestConnection()
        {
            try
            {
                string databaseName = BLDatabaseTest.GetDatabaseName();
                return Ok(Response<object>.Success(new
                {
                    Connected = true,
                    Database = databaseName
                }));
            }
            catch(Exception)
            {
                return Content(System.Net.HttpStatusCode.InternalServerError,
                    Response<object>.Error("Database connection test failed.", System.Net.HttpStatusCode.InternalServerError));
            }
        }
    }
}
