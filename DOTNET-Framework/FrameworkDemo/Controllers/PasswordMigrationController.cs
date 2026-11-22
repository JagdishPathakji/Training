using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using FrameworkDemo.Database;

namespace FrameworkDemo.Controllers
{
    public class PasswordMigrationController : ApiController
    {
        [Route("api/maintenance/password-migration")]
        [HttpPut]
        public IHttpActionResult MigratePasswords()
        {
            try
            {
                PasswordMigration.Run();

                return Ok(new
                {
                    message = "Password migration completed."
                });
            }
            catch (Exception exception)
            {
                return InternalServerError(exception);
            }
        }
    }
}