using System.Net;
using CoreDemoProject.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoreDemoProject.Filters;

/// <summary>
/// Returns invalid ModelState errors in the standard Response format.
/// </summary>
public sealed class ValidationActionFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
            return;

        Dictionary<string, string[]> objErrors = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                x => x.Key,
                x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        context.Result = new BadRequestObjectResult(new Response<object>
        {
            IsError = true,
            Message = "Validation failed.",
            Data = objErrors,
            ErrorStatusCode = HttpStatusCode.BadRequest
        });
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}

/*
context.ModelState
├── IsValid = false
│
├── Key: "Title"
│     ├── RawValue        = ""
│     ├── ValidationState = Invalid
│     └── Errors          = [ ModelError { ErrorMessage = "Title is required." } ]
│
├── Key: "Blocks"
│     ├── RawValue        = []
│     ├── ValidationState = Invalid
│     └── Errors          = [ ModelError { ErrorMessage = "At least one block is required." } ]
│
└── Key: "Blocks[0].Type"   (example if a valid item was also sent)
      ├── RawValue        = "Text"
      ├── ValidationState = Valid
      └── Errors          = []   <-- empty! (That's why .Where(x => x.Value?.Errors.Count > 0) skips it) 
*/

/*
ActionExecutingContext
├── HttpContext       -> current HTTP Request, Response, Headers, User
├── Controller        -> instance of CLArticleController
├── ActionArguments   -> Dictionary<string, object?> of bound parameters:
│                        { "request": dtoCreateArticleRequest { Title = "", Blocks = [] } }
├── ModelState        -> validation results (see below)
└── Result            -> null (assigning a non-null IActionResult here skips the Controller!)
*/

/*
ActionExecutedContext
├── HttpContext       -> same HTTP Request/Response
├── Result            -> whatever the Controller returned (e.g., OkObjectResult / BadRequestObjectResult)
├── Canceled          -> true if OnActionExecuting short-circuited by setting context.Result
├── Exception         -> null (or the Exception if the Controller crashed)
└── ExceptionHandled  -> false (we leave exception handling to GlobalExceptionMiddleware) 
*/