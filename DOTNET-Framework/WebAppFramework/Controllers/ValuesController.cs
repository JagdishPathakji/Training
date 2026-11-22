using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace WebAppFramework.Controllers
{
    [RoutePrefix("api/values")]
    public class ValuesController : ApiController
    {
        [HttpGet]
        [Route("")]
        public string GetValue()
        {
            return "Hello from API";
        }

        [HttpGet]
        [Route("{id:int}")]
        public string GetValueById(int id)
        {
            return $"Value for ID: {id}";
        }

        [HttpPost]
        [Route("")]
        public string Create()
        {
            return "Value created";
        }

        [HttpPut]
        [Route("")]
        public string Update()
        {
            return "Value updated";
        }

        [HttpDelete]
        [Route("")]
        public string Delete()
        {
            return "Value deleted";
        }

        [HttpGet]
        // ? makes parameter optional
        // default for id1 is 10
        [Route("~/api/catalog/{id1:int}/{id2:int=10}")]
        // overrides the api/values route prefix and uses the full route specified in the Route attribute
        public string GetValueByTwoIds(int id1, int id2)
        {
            return $"Values for IDs: {id1} and {id2}";
        }

        [NonAction]
        public string FormatName()
        {
            return "Jagdish";
        }
    }
}

/*
-  ApiController: base class for ASP.NET Web API controllers.
- ValuesController: controller class; the Controller suffix is conventionally removed when matching a controller name in the route.
- GetValue(): action method that can handle requests.
- [HttpGet]: restricts this action to HTTP GET.
- return: supplies the result that Web API converts into an HTTP response.
- [NonAction] tells Web API not to treat FormatName() as an API action. It can still be called from other C# code in the class.
 */

/*
HTTP Method attributes:
[HttpGet] - restricts the action to HTTP GET requests.
[HttpPost] - restricts the action to HTTP POST requests.
[HttpPut] - restricts the action to HTTP PUT requests.
[HttpDelete] - restricts the action to HTTP DELETE requests.
[HttpPatch] - restricts the action to HTTP PATCH requests.
[HttpHead] - restricts the action to HTTP HEAD requests. (Retrive headers without a response body)
[HttpOptions] - restricts the action to HTTP OPTIONS requests. (Discover supported communication options)
*/

/*
Route template	        Example URL	                    Captured value
api/files/{filePath}	/api/files/notes.pdf        	notes.pdf
api/files/{*filePath}	/api/files/documents/notes.pdf	documents/notes.pdf 
*/

/*
Error codes:
1xx - informational - Request received, continuing process
2xx - success - The action was successfully received, understood, and accepted
3xx - redirection - Further action must be taken in order to complete the request
4xx - client error - The request contains bad syntax or cannot be fulfilled
5xx - server error - The server failed to fulfill an apparently valid request

400 - Bad request - Invalid request or input
401 - Unauthorized - Authentication is required and has failed or has not yet been provided
402 - Payment required - Reserved for future use
403 - Forbidden - The request was valid, but the server is refusing action. The user might not have the necessary permissions for a resource.
404 - Not found - The requested resource could not be found but may be available in the future. Subsequent requests by the client are permissible.
405 - Method not allowed - A request method is not supported for the requested resource
408 - Request timeout - The server timed out waiting for the request
429 - Too many requests - The user has sent too many requests in a given amount of time ("rate limiting")

500 - Internal server error - An error has occurred and the request could not be completed

200 - OK - The request was successful
201 - Resource created - The request was successful and a new resource was created as a result
204 - No content - The request was successful but there is no representation to return (i.e. the response is empty)
*/