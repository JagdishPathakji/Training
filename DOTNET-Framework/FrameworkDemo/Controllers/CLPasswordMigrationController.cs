using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using FrameworkDemo.BusinessLogic;
using FrameworkDemo.Helpers;

namespace FrameworkDemo.Controllers
{
    public class CLPasswordMigrationController : ApiController
    {
        [Route("api/maintenance/password-migration")]
        [HttpPut]
        public IHttpActionResult MigratePasswords()
        {
            try
            {
                BLPasswordMigration.Run();

                return Ok(Response<object>.Success(new
                {
                    message = "Password migration completed."
                }));
            }
            catch (Exception)
            {
                return Content(System.Net.HttpStatusCode.InternalServerError,
                    Response<object>.Error("Password migration failed.", System.Net.HttpStatusCode.InternalServerError));
            }
        }
    }
}
