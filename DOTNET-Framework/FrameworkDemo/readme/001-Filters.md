# 1. What is a Filter ?
A filter is code that ASP.NET Web API automatically execute at a particular stage of processing an HTTP request. 
Normally, a request reaches a controller action, the action executes, and Web API returns a response.
Filters give us places to run additional logic around that process.

# 2. What problem does it solve ?
Suppose we have 20 controller actions and want to log how long each action takes. Without a filter, we might write timing code inside every action. W
With an `ActionFilter`, we can write the timing logic once and apply it to multiple actions.

Filters are useful for things such as:
	- checking authentication
	- checking whether a user has the requested role (authorization)
	- validating incoming data
	- logging requests and responses
	- measuring action execution time
	- handling exceptions that reach the exception filter
Web API calls the filter automatically when the relevant stage is reached.

# 3. Types of filters in .NET Framework Web API
ASP.NET Web API has four main types of filter.

1. Authentication Filter:
	Establishes who the user is from the supplied credentials.
2. Authorization Filter:
	Checks whether the user is allowed to access the action.
3. Action Filter:
	Runs logic before or after the controller action executes.
4. Exception Filter:
	Handles eligible exceptions thrown during Web API processing.

# 4. Where do filters fit in the request flow ?
Browser / Postman / Swagger  --- IIS --- ASP.NET Web API --- Routing selects action --- Authentication filters --- Authorization filters --- Action filters (before) --- Controller action --- Action filters (after) -- HTTP response

Exception filters can run when an eligible exception occurs during controller or action processing. They are not a normal step on every successful request.
A filter can also stop the request early by producing a response. For example, authorization can deny access before the controller action executes.





## Authentication Filter
An authentication filter is a component that Web API can call before executing the controller action. It can:
	- read credentials from the request
	- validate those credentials
	- establish the user's identity
	- reject invalid credentials
A Web API authentication filter implements `IAuthenticationFilter`. 

### Where does it execute ?
Imagine we have configured our own authenticated filter.
Request -- IIS -- ASP.NET Web API -- Routing -- Authentication Filter -- Authorization Filter -- Controller Action -- BL -- DB.

Authentication establishes the identity first. Authorization then decides whether that identity is allowed to execute the action.

### What does the filter actually receive ?
Web API calls this method. 
```csharp
public Task AuthenticateAsync(HttpAuthenticationContext context, CancellationToken cancellationToken)
```
- HttpAuthenticationContext context
	`context` is an object supplied by Web API.
	It provides access to information about the authentication process.
		context.Request - The incoming HTTP request
		context.Principal - The authenticated user's identity and roles
		context.ErrorResult - An error result if authentication fails

### How to read and validate and generate an user identity ?
```csharp
var request = context.Request;
var authorization = request.Headers.Authorization;
// authorization has 
// Scheme    = "Bearer"
// Parameter = "abc123"
```
The authentication filter has three possible outcomes:
	- No credentials supplied: Leave identity unset and let authorization decide whether access is required
	- Invalid credentials: Set `context.ErrorResult` to reject authentication
	- Valid credentials: Set `context.Principal` to the authenticated identity
After successful validation, the filter can assign an `IPrincipal` to:
	`context.Principal`
Later, inside the controller, we can access them through:
	`User.Identity.Name`
	`User.IsRole("Author")`

### What methods does the filter have ?
`AuthenticateAsync()` - Before authorization and the action - Estiablish user's identity
`ChallengeAsync()` - During response processing - Add an authenntication challenege when appropriate

### Authentication Filter — Both methods in depth
```csharp
Task AuthenticateAsync(
    HttpAuthenticationContext context,
    CancellationToken cancellationToken);

Task ChallengeAsync(
    HttpAuthenticationChallengeContext context,
    CancellationToken cancellationToken);
```

1. AuthenticateAsync()
Its purpose is to establish who sent the request.
Sample code:
```csharp
public Task AuthenticateAsync(
    HttpAuthenticationContext context,
    CancellationToken cancellationToken)
{
    var authorization = context.Request.Headers.Authorization;

	// FromResult(): Creates a task that is already completed.
	// The 0 has no special authentication meaning.
	// FromResult() requires a value because it creates a Task<T> containing that value. Web API only needs to know the operation has finished.
	// we can also use return Task.CompletedTask;
    if (authorization == null)
        return Task.FromResult(0);

    if (authorization.Scheme != "Bearer")
        return Task.FromResult(0);

    string token = authorization.Parameter;

    // Validate token here using a JWT validation library.

    return Task.FromResult(0);
}
```

2. ChallengeAsync()
Its purpose is to arrange for an authentication challenge to be added to the response when appropriate. (add headers etc after response is made)











## Authorization Filter
Suppose a user sends a JWT. Authentication validates it and establishes the user's identity.
Now imagine that user is a Reader and sends
```http
POST /api/articles
Authorization: Bearer <valid-reader-token>
```
Creating an article requires the Author role.
The user is authenticated, but they lack permission to create an article.
The Authorization Filter checks whether the user can access the selected action. If permission is denied, Web API skips the controller action.

An authorization filter runs before the controller action.

They provide different levels of control over the same authorization process.
Way	What you write yourself	When to use
AuthorizeAttribute	Override the permission check	Role and user checks
AuthorizationFilterAttribute	Write the check and response handling	More customized synchronous rules
IAuthorizationFilter	Implement the authorization execution method	Full control, including asynchronous checks
Way 1 — Inherit AuthorizeAttribute
public class RequireAuthorAttribute : AuthorizeAttribute
{
    protected override bool IsAuthorized(
        HttpActionContext actionContext)
    {
        var user = actionContext.RequestContext.Principal;

        return user?.Identity?.IsAuthenticated == true
            && user.IsInRole("Author");
    }
}
We write the permission check.

The parent class already provides the surrounding authorization behavior, including handling a denied request.

We can also override HandleUnauthorizedRequest() to return our own error response.
Way 2 — Inherit AuthorizationFilterAttribute
public class RequireAuthorAttribute
    : AuthorizationFilterAttribute
{
    public override void OnAuthorization(
        HttpActionContext actionContext)
    {
        var user = actionContext.RequestContext.Principal;

        if (user?.Identity?.IsAuthenticated != true ||
            !user.IsInRole("Author"))
        {
            actionContext.Response =
                new HttpResponseMessage(
                    HttpStatusCode.Unauthorized);
        }
    }
}
Here we explicitly decide when to create the denial response.
Way 3 — Implement IAuthorizationFilter
public class RequireAuthorAttribute
    : Attribute, IAuthorizationFilter
{
    public bool AllowMultiple => false;

    public Task<HttpResponseMessage>
        ExecuteAuthorizationFilterAsync(
            HttpActionContext context,
            CancellationToken cancellationToken,
            Func<Task<HttpResponseMessage>> continuation)
    {
        var user = context.RequestContext.Principal;

        if (user?.Identity?.IsAuthenticated != true ||
            !user.IsInRole("Author"))
        {
            return Task.FromResult(
                new HttpResponseMessage(
                    HttpStatusCode.Unauthorized));
        }

        return continuation();
    }
}
Here we control whether the next stage executes by calling continuation().

This approach is useful when authorization requires asynchronous work, such as checking permissions in a database.


















## Action Filter
An Action Filter lets us execute code before and after a controller action executes. 
The flow can look like this:
Request
   ↓
Authentication Filter
   ↓
Authorization Filter
   ↓
Action Filter — Before
   ↓
CreateArticle()
   ↓
Action Filter — After
   ↓
Response

### What problem does it solve ?
Suppose we want to record when each controller starts and finishes. Without an Action Filter, we could write logging code inside every action.
We would repeat that code in other actions.
With an Action Filter, we can write the logging logic once and apply the filter to multiple actions.

### What methods does it have ?
Web API provides ActionFilterAttribute inside
    `using System.Web.Http.Filters;`
Two commonly used methods are:
```csharp
public override void OnActionExecuting(
    HttpActionContext actionContext)
{
    // Before controller action
}
public override void OnActionExecuted(
    HttpActionExecutedContext actionExecutedContext)
{
    // After controller action
}
```

### Where would we use it?
- Logging action execution
- Measuring how long an action takes
- Reusable request validation
- Inspecting or modifying an action response

### Action Filter — OnActionExecuting()
1. When does it execute?
Suppose your controller has
[MyActionFilter]
[HttpPost]
[RequireRole(Roles = "Author")]
public IHttpActionResult CreateArticle(dtoCreateArticle request)
{
    // Create article
}
The flow is
Request
   ↓
Authentication filter
   ↓
Authorization filter
   ↓
OnActionExecuting()  ← Here
   ↓
CreateArticle()
   ↓
OnActionExecuted()
   ↓
Response
OnActionExecuting() executes before the controller method.

2. What does the method look like?
public override void OnActionExecuting(
    HttpActionContext actionContext)
{
    // Your code
}
- override — provides your implementation of the inherited method.
- void — the method returns no value.
- OnActionExecuting — the method Web API calls before the action.
- HttpActionContext — a class containing information about the current action and request.
- actionContext — the variable holding that object.

3. What is inside actionContext?
Suppose a client sends
POST /api/articles
With this body
{
  "title": "Introduction to C#"
}
Inside OnActionExecuting(), you can access
Code	What it contains
actionContext.Request	The HTTP request
actionContext.Request.Method	POST, GET, PUT, etc.
actionContext.Request.RequestUri	Request URL
actionContext.ActionDescriptor	Information about the selected action
actionContext.ActionDescriptor.ActionName	CreateArticle
actionContext.ActionArguments	Values passed to the action parameters
actionContext.ModelState	Results of model binding and validation
actionContext.ControllerContext	Information about the selected controller
actionContext.Response	A response you can set to stop execution

4. Practical example
using System.Diagnostics;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

public class MyActionFilterAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(
        HttpActionContext actionContext)
    {
        string actionName =
            actionContext.ActionDescriptor.ActionName;

        Debug.WriteLine(actionName);
    }
}
If the request targets CreateArticle(), the Visual Studio Debug output will show
CreateArticle
The filter runs, then the controller action runs.

5. Can it stop the controller action?
Yes. Set actionContext.Response.
public override void OnActionExecuting(
    HttpActionContext actionContext)
{
    actionContext.Response =
        actionContext.Request.CreateResponse(
            HttpStatusCode.BadRequest,
            "Invalid request.");
}
This requires
using System.Net;
using System.Net.Http;
Now the flow becomes
OnActionExecuting()
   ↓
Response assigned
   ↓
CreateArticle() is skipped
   ↓
Client receives 400 Bad Request
This example always blocks the action. In real code, put the response assignment inside a condition.

6. Who calls this method?
Web API itself.

You inherit from
ActionFilterAttribute
And apply your filter
[MyActionFilter]
Web API finds the attribute and invokes its filter methods during action execution.

You never manually call OnActionExecuting().

### Action Filter — OnActionExecuted()
This method runs after the controller action executes.
1. Where does it fit?
Request
   ↓
Authentication filter
   ↓
Authorization filter
   ↓
OnActionExecuting()
   ↓
Controller action
   ↓
OnActionExecuted()  ← Here
   ↓
Response sent to client

2. Method code
public override void OnActionExecuted(
    HttpActionExecutedContext actionExecutedContext)
{
    // Code after the action executes
}
- override — replaces the inherited method implementation.
- void — returns no value.
- HttpActionExecutedContext — contains information about the completed action, its response, and any exception.
- actionExecutedContext — variable holding that object.

3. What does actionExecutedContext contain?
Property	Meaning
actionExecutedContext.ActionContext	Information about the action
actionExecutedContext.Response	HTTP response, if available
actionExecutedContext.Exception	Exception if one occurred and is available
actionExecutedContext.Request	Original HTTP request

4. Practical example
using System.Diagnostics;
using System.Web.Http.Filters;

public class MyActionFilterAttribute : ActionFilterAttribute
{
    public override void OnActionExecuted(
        HttpActionExecutedContext actionExecutedContext)
    {
        Debug.WriteLine("Action execution finished");

        if (actionExecutedContext.Response != null)
        {
            Debug.WriteLine(
                actionExecutedContext.Response.StatusCode);
        }
    }
}
Suppose CreateArticle() returns HTTP 201.

Visual Studio Debug output could show
Action execution finished
Created

5. What if the action throws an exception?
if (actionExecutedContext.Exception != null)
{
    Debug.WriteLine(
        actionExecutedContext.Exception.Message);
}
This lets you inspect an exception reported to the filter.

6. Can we change the response?
Yes.
if (actionExecutedContext.Response != null)
{
    actionExecutedContext.Response.Headers.Add(
        "X-Processed-By",
        "MyActionFilter");
}
The client receives an additional HTTP header.
X-Processed-By: MyActionFilter

7. Why have both methods?
OnActionExecuting()
   ↓
Start measuring time
   ↓
CreateArticle()
   ↓
OnActionExecuted()
   ↓
Calculate elapsed time
Together, they can measure how long the action takes.