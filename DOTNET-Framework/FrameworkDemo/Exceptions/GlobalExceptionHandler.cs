using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Web;
using System.Web.Http.ExceptionHandling;
using System.Web.Http.Results;
using FrameworkDemo.Helpers;

namespace FrameworkDemo.Exceptions
{
    public class GlobalExceptionHandler : ExceptionHandler
    {
        // Web API calls this method when an eligible exception reaches the global exception-handling stage
        public override void Handle(ExceptionHandlerContext context)
        {
            // Create an HTTP response associated with the request.
            // Set status 500 and provide a safe error message.
            HttpResponseMessage response = context.Request.CreateResponse(
                System.Net.HttpStatusCode.InternalServerError,
                Response<object>.Error(
                    "An unexpected error occurred.",
                    System.Net.HttpStatusCode.InternalServerError)
            );

            // Assigning it tells Web API what result to return.
            context.Result = new ResponseMessageResult(response);
        }
    }
}
