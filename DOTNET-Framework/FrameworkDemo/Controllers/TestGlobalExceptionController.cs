using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;

namespace FrameworkDemo.Controllers
{
    public class TestGlobalExceptionController : ApiController
    {
        [HttpGet]
        [Route("api/test-global-exception")]
        public IHttpActionResult Get()
        {
            // This will throw an exception to test the global exception handler
            throw new Exception("This is a test exception.");
        }
    }
}
