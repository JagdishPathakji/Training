# Middlewares in .NET Core


### What is middleware ?
Middleware is a component that participates in processing an HTTP request. It can
- inspect or change the request
- pass the request to the next component
- inspect or change the response as it comes back
- stop the pipeline and produce a response itself

Middleware is useful for work that applies to many endpoints. For example, HTTPS redirection, CORS, authentication and logging shouldn't be reimplemented inside every controller. ASP.NET Core connects these components into a request pipeline.

The pipeline is configured at application startup. When requests arrive, they flow through that configured pipeline. Each request has its own `HttpContext`, which holds the request, response and current user.


### Why does order matter in middleware ?
Each middleware is placed before or after other components. That matters when one component needs information or work produced by another.

For example:
- Authorization needs authentication to have established the current user. So authentication middleware must be before authorization.
- CORS needs a chance to handle a browser's preflight request before authorization rejects it.
- An exception handler needs to surrond later components so it can their exceptions.

A middleware can also short-circuit. It sends a response without passing the request further. If authorization rejects a request, the controller action doesn't run.


### How does the request travel through the pipeline ?
Imagine middleware A, B, and C followed by an endpoint.
```plaintext
Request -> A -> B -> C -> Endpoint
Endpoint -> C -> B -> A -> Response
```

The request enters in registration order. Once the endpoint produces a result, the response unwinds through the components in reverse order. This lets middleware do work both before and after the endpoint.


### A typical Web API order
```csharp
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```
1. UseHttpsRedirection may redirect an HTTP request to HTTPS.
2. UseRouting matches the URL and HTTP method to an endpoint. WebApplication can add routing automatically in the minimal hosting model, but showing it here makes its position clear.
3. UseCors handles the browser’s cross-origin rules. It comes after routing so it can use the selected endpoint’s metadata, and before authentication and authorization.
4. UseAuthentication checks the request’s credentials, such as a bearer token, and establishes the user if they’re valid.
5. UseAuthorization checks whether that user can access the selected endpoint.
6. MapControllers registers the controller endpoints that routing can select.

- app.MapControllers() registers the controller endpoints the app can handle.
- app.UseRouting() matches each incoming request to one of those registered endpoints.

- During startup, in source order: UseRouting() runs as a setup call, then UseAuthorization(), then MapControllers().
- During a request: the routing middleware added by UseRouting() runs and matches the request against the endpoints that MapControllers() registered during startup.


### Middleware order
There isn't one mandatory sequence for every ASP.NET Core app. The right order depends on which middleware you use and what information each component needs. These are the main ordering rules.

1. Put exception handling early
An exception handler can only catch exceptions thrown by components that run after it. It belongs near the start of the pipeline, so failures farther along can pass back through it and be turned into an error response.

In development, the minimal hosting model can add the developer exception page automatically. A production API should use a configured exception handler that returns a controlled error response.

2. Apply HTTPS protections before endpoint handling
HTTPS redirection redirects an incoming HTTP request to HTTPS. 

3. Keep CORS, authentication, and authorization in the required order
CORS must run before authentication and authorization so a browser’s CORS preflight request can be handled correctly. Authentication must run before authorization because authorization needs the authenticated user.

4. Account for middleware that can short-circuit
Static-file middleware may serve a file immediately and stop the pipeline. If it runs before authentication, those files are served without an authentication check. That is appropriate for public assets; it doesn’t make those files private.


### Built-in middleware 1: Exception Handling
Its job is to catch an unhandled exception from later middleware or a controller and return a controlled error response.

Add the service registration before builder.Build():
```csharp
builder.Services.AddProblemDetails();
```
And the middleware near start of the pipeline:
```csharp
WebApplication app = builder.Build();
app.UseExceptionHandler();
// other middleware and endpoints follow
```
AddProblemDetails() provides the standard error-response service. UseExceptionHandler() adds the middleware that catches unhandled exceptions from components placed after it. Putting it early lets it cover the rest of the pipeline.

### Built-in middleware 2: HTTPS redirection
`UseHttpsRedirection` redirects requests made with HTTP to the same URL using HTTPS. Its purpose is to guide clients towards an encrypted connection. To add this middleware, we add this line to Program.cs before routing and endpoints:
```csharp
app.UseHttpsRedirection();
```

#### What happens to a request ?
For an HTTP request, such as:
```http
GET http://localhost:5203/api/users/alex
```
the middleware returns a `307 temporary redirect response` with a `Location` header pointing to the HTTPS URL. The client can then repeat the request over HTTPS. A 307 preserves the request method, so a redirected POST remains a POST.

If the request already uses HTTPS, the middleware passes it to the next component.


### Built-in middleware 3: HSTS 
`HSTS` stands for `HTTP Strict Transport Security`. It's a policy that a server sends to a browser using `Strict-Transport-Security` response header.

The header tells the browser: "For this site, use HTTPS for future requests for the amount of time specified."

#### Why it exists ?
Imagine someone enters `http://example.com` in their browser. With HTTPS redirection alone, the browser first sends HTTP request to the server which then redirects it to HTTPS. That initial request is still send without encryption.

After a browser has received HSTS header over a valid HTTPS connection, it remembers the policy. Later, if the user enters `http://example.com`, the browser upgrades the URL to HTTPS before making the request. The HTTP request never goes to the server.

`The first visit still needs to establish trust over HTTPS. HSTS protects later visits. It doesn't remove the first-visit limitation unless the site is included in browser's HSTS preload list.`

#### What the middleware does ?
ASP.NET Core's `UseHsts()` adds the HSTS response header to HTTPS responses. It's commonly enabled outside Development. Browsers remembers HSTS policies, which can make local development harder if browser caches a policies for a local site. 
```csharp
if(!app.Environment.Development) {
    app.UseHsts();
}
app.UseHttpsRedirection();
```
One important limit: HSTS is a browser instruction. Other API clients may ignore it. HTTPS Redirection and HSTS middleware can work together. Redirection handles HTTP requests that reach the server; HSTS helps browsers avoid sending those later HTTP requests in the first place.

#### HSTS and HTTPS Redirection order
##### HSTS First
- HTTP Request:
    1. HSTS sees HTTP, so it doesn't add the HSTS header. It passes the request onward.
    2. HTTPS redirection returns a redirect response and stops the pipeline.
    3. The client follows the redirect and makes a new HTTPS request.
- New HTTPS Request:
    1. HSTS sees HTTPS and arranges for the reponse to include its header.
    2. HTTPS redirection sees HTTPS and passes the request forward.
    3. The controller runs. The HTTPS response includes the HSTS header.

##### HTTPS Redirection First
- HTTP Request
    1. The HTTPS redirection returns a redirect and stops the pipeline before HSTS runs.
    2. The client follows the redirect and makes a new HTTPS request.
- New HTTPS Request
    1. HTTPS redirection sees HTTPS and passes the request onward.
    2. HSTS sees HTTPS and arranges for the response to include its header.
    3. The controller runs. The HTTPS response includes the HSTS header,

##### Where placing HSTS late can cause a problem
If a middleware after HTTPS Redirection returns the response, the HSTS header will be left unsended with the response header. Example:
```csharp
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseHsts();
```
Here, If `UseStaticFiles();` sends the response, it would be sent without HSTS response. So it is recommended to keep HSTS before HTTPS Redirection.


### Built-in middleware 4: Static files
Static-file middleware serves files such as images, css, and Js directly from disk. The content is already in a file; the app doesn't need to run a controller action to create it.

For the default setup, files go in the project's `wwwroot` folder. Add this line to the pipeline to serve them:
```csharp
app.UseStaticFiles();
```
For example, if this file exists:
```plaintext
wwwroot/images/logo.png
```
a client can request:
```http
GET /images/logo.png
```
The middleware finds the file, writes it to the response, and `short-circuits` the pipeline. The request doesn't continue to routing or a controller. If no matching file exists, it passes the request to the next middleware.

#### The important access rule
Files served by `UseStaticFiles()` are publicly accessible. The middleware doesn't check `[Authorize]` or require a JWT. So `wwwroot` is appropriate for public assets, not private files or documents. The middleware is optional. 

#### How file is searched for serving ?
By default, serves the files from the app's web root which is usually project's `wwwroot` directory. It doesn't search your whole project for a file with a matching name. It maps the URL path to the same relative path under the web root.
```plaintext
Request:      /images/logo.png
Web root:     <app-root>/wwwroot
File checked: <app-root>/wwwroot/images/logo.png
```
If that file exists, the middleware servers it. If it doesn't, the middleware passes the request to the next component.


### Built-in middleware 5: [Covered CORS, authentication and authorization middleware before]


### Writing custom middleware
ASP.NET Core calls middleware in the order it appears in the request pipeline. Each middleware can inspect or change the request, pass it to the next middleware, and then inspect or change the response as it travels back.

Custom middleware is code you write for a task that should apply across requests - for example, recording request timining, or adding a response header. It's useful when the behavior belongs to the request pipeline rather than to one specific controller action.

For our first example, we'll use a response header. The middleware will let the request continue, then add a header to the response. That gives us a simple way to see both parts of the flow.

#### The shape of middleware
```csharp
public sealed class ExampleMiddleware {
    
    private readonly RequestDelegate _next;

    public ExampleMiddleware(RequestDelegate next) {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context) {
        
        // work before the next middleware
        Task nextTask = _next(context);
        // work after the next middleware
        return nextTask;
    }
}
```

#### Understanding the code 
This is a normal C# class following a pattern that ASP.NET Core recognizes as middleware. It doesn't inherit from a base class or implement an interface. The important part is that it has a constructor receiving a `RequestDelegate`, plus a public `Invoke` or `InvokeAsync` method that receives an `HttpContext` and returns a `Task`.

##### HttpContext: the current HTTP exchange
`HttpContext` represents one request being handled and the response being created. It is an ASP.NET Core class from the `Microsoft.AspNetCore.Http` namespace.

It gives the code handling a request access to things such as:
```csharp
context.Request // incoming request
context.Response // outgoing response
context.User // identity and claims, if authenticated
context.Items // data shared during this request
context.RequestAborted // signal that the client disconnected/cancelled
```
`HttpContext` is an abstract type. When a request arrives, the ASP.NET Core server and hosting infrastructure create the concrete context object used for that request and pass it through the pipeline. Your middleware receives that object as a method argument; it doesn't create it itself.

Conceptually, it looks like:
```plaintext
HttpContext for this request
├── Request
│   ├── Method: GET
│   ├── Path: /api/users
│   ├── Headers: ...
│   └── Body: ...
├── Response
│   ├── StatusCode: 200
│   ├── Headers: ...
│   └── Body: ...
├── User
└── RequestAborted
```

For example, a middleware could inspect the path:
```csharp
string requestPath = context.Request.Path;
// or add a header response
context.Response.Headers["X-Example"] = "Middleware";
```

#### RequestDelegate: the rest of the pipeline
`RequestDelegate` is a delegate type from `Microsoft.AspNetCore.Http`. A delegate represents a callable method. 
This particular delegate represents a method that:
- accepts an HttpContext
- returns a Task

Its shape is equivalent to:
```csharp
public delegate Task RequestDelegate(HttpContext context);
```
so `_next` is not a special keyword. It's a field whose type says: "I can call the next part of the pipeline with this request's context, and I'll get back a `Task` representing that work.

In this constructor, ASP.NET Core supplied `RequestDelegate` for the middleware that follows this one in the pipeline. The constructor saves it in `_next` so the middleware can call it later. The name `next` is just a parameter name chosen by the programmer.

When this runs:
```
_next(context)
```
it passes the same request's `HttpContext` onward. The next middleware may call another middleware and eventually the pipeline reach an endpoint, such as a controller action.

#### Task: representing work that finishes later
`Task` comes from the .NET type `System.Threading.Tasks.Task`. It represents an operation that is in progress or has completed. 

It tells ASP.NET Core: “Calling this middleware starts handling this request; here is the task that represents when my handling is complete.”

##### Why the method is named InvokeAsync
`InvokeAsync` is a convention recognized by ASP.NET Core middleware activation. For class-based middleware registered with `UseMiddleware<T>()`, the method must be public, return Task, and accept `HttpContext` as its first parameter. The accepted names are `Invoke` and `InvokeAsync`.

`Async` is the name communicates that the method participates in asynchronous request handling. It is not a C# keyword, and the compiler does not make the method asynchronous just because of its name. 

#### Doubts
RequestDelegate next comes from pipeline construction. When you add the middleware with UseMiddleware<ExampleMiddleware>(), ASP.NET Core builds the pipeline and gives this middleware a delegate for the next step. The constructor stores that delegate in _next. It isn’t an ordinary service you register in DI. Other constructor dependencies, if any, can come from DI.

HttpContext context comes from the pipeline for each request. When a request arrives, the server and ASP.NET Core hosting infrastructure create the context and pass it to each middleware’s Invoke or InvokeAsync method. In this conventional middleware pattern, it isn’t passed to the constructor and isn’t retrieved from DI.