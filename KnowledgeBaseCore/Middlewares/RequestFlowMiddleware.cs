using Microsoft.AspNetCore.Http;
using ServiceStack;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace KnowledgeBaseCore.Middlewares
{
    public sealed class RequestFlowMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestFlowMiddleware> _logger;

        public RequestFlowMiddleware(RequestDelegate next, ILogger<RequestFlowMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }
        
        public Task Invoke(HttpContext context)
        {

            /* 
            WriteAsync writes the response body.ASP.NET Core uses an asynchronous write because sending data over the network can take time; synchronous response-body writes are disabled by default in its servers.
            */

            /*
            Your middleware can handle /middleware-stop even though no controller endpoint matches that path. The request reaches the middleware because it is part of the pipeline, and this branch returns without calling _next(context). Processing stops there, so the later endpoint handling never gets a chance to produce a 404.

             The request may already have been checked for a route before your middleware runs. An unmatched route doesn’t automatically stop the pipeline at that point. So the accurate rule is: if a request reaches your middleware, and your middleware short-circuits it, it can respond whether or not a controller endpoint matches. 
            */
            if (context.Request.Path == "/middleware-stop")
            {
                context.Response.StatusCode = 200;
                context.Response.ContentType = "text/plain";

                /*
                HttpResponse.WriteAsync(...) returns a Task, so this would match the middleware method’s return type. 
                */
                return context.Response.WriteAsync(
                    "The request was handled by middleware.");
            }

            _logger.LogInformation(
                "Request {RequestMethod} {RequestPath} reached the custom middleware.",
                context.Request.Method,
                context.Request.Path);

            /*
            The callback runs as part of ASP.NET Core completing the response, after the server has finished sending it. It’s suitable for logging or cleanup. At that point, the response has already been sent, so the callback can’t change what the client receives.

            Registering the callback means ASP.NET Core records that function to run later. The call to OnCompleted does not run the function immediately. ASP.NET Core calls it when response processing finishes.

            So OnCompleted is a method on the response object. Its job is to accept a callback and schedule it for that completion point.


            In example:
            1. Middleware calls OnCompleted and gives ASP.NET Core the callback.
            2. Middleware returns _next(context).
            3. The endpoint creates the response, and ASP.NET Core sends it.
            4. When ASP.NET Core finishes sending the response, it calls the callback.

            That makes OnCompleted useful for work such as logging that a response finished or cleaning up request-related resources. The callback runs too late to change the response sent to the client.

            The key point is: OnCompleted stores your callback, and ASP.NET Core runs it after response processing finishes.
            */

            context.Response.OnCompleted(() =>
            {
                _logger.LogInformation(
                    "Request {RequestMethod} {RequestPath} completed with status code {StatusCode}.",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode);

                return Task.CompletedTask;
            });

            return _next(context);
        }
    }
}
