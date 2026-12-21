using FrameworkDemo.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using FrameworkDemo.Helpers;

namespace FrameworkDemo.Controllers
{
    public class ValuesController : ApiController
    {
        // GET api/values
        [RequireRole]
        public Response<IEnumerable<string>> Get()
        {
            return Response<IEnumerable<string>>.Success(new string[] { "value1", "value2" });
        }

        // GET api/values/5
        public Response<string> Get(int id)
        {
            return Response<string>.Success("value");
        }

        // POST api/values
        public Response<object> Post([FromBody] string value)
        {
            return Response<object>.Success(null);
        }

        // PUT api/values/5
        public Response<object> Put(int id, [FromBody] string value)
        {
            return Response<object>.Success(null);
        }

        // DELETE api/values/5
        public Response<object> Delete(int id)
        {
            return Response<object>.Success(null);
        }
    }
}
