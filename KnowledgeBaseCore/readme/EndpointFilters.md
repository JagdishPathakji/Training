## Endpoint filters: what they are and where they run
A Minimal API endpoint filter lets you run reusable logic around a particular endpoint's handler. For example, a filter could check an input before the handler runs, then inspect or adjust the handler's returned result.

Filters are useful when several endpoints need the same endpoint level behavior, such as checking a request parameter or applying a version rule. .NET 10's automatic Minimal API validation also uses an endpoint filter internally.

## Where a filter fits in the request flow
```plaintext
Request
-> middleware pipeline
-> routing selects an endpoint
-> parameters are bound
-> endpoint filter runs
    -> endpoint handler runs
    -> filter continues after the handler
-> response is produced
```
A filter only applies once routing has selected its endpoint. Middleware can run for requests more broadly, including requests that don't match a mapped endpoint. So, for example:
- Use middleware for behavior that should apply broadly across the application.
- Use an endpoint filter for behavior tied to selected endpoint handlers.
"After the handler" means the filter continues after the handler returns the result; it does not mean the response has already been sent to the client.

Distinction:
- Middleware wraps the application request flow.
- An endpoint filter wraps selected endpoint handlers.

## Using Route group to group the API endpoints and apply a common filter 
```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

RouteGroupBuilder productEndpoints = app.MapGroup("/api/products");

productEndpoints.AddEndpointFilter(async (EndpointFilterInvocationContext context, EndpointFilterDelegate next) => {
    
    Console.WriteLine("Before a product endpoint handler");

    object? result = await next(context);

    Console.WriteLine("After a product endpoint handler");

    return result;
});

productEndpoint.MapGet("/", () => "List of Products");
productEndpoints.MapGet("/{productId:int}", (int productId) => $"Product: {productId}");
```

## The request flow
A client sends:
```http
GET /api/products/7
```

#### Phase 1: The app starts and registers its endpoint
This happens once during startup, before any request reaches these endpoints.
1. app.MapGroup("/api/products") creates a group with the shared URL prefix "/api/products".
2. productEndpoints.AddEndpointFilter(...) attaches the filter to endpoints in that group.
3. productEndpoints.MapGet(...) adds a GET endpoint to the group. Its full path is `/api/products/{productId:int}`.
4. The application starts listening for requests.
These calls set up endpoint definitions. They do not handle a request at the moment they run. The filter runs later, when a request selects one of the group's endpoints.

#### Phase 2: The request reaches ASP.NET Core
The client sends the HTTP request across the network. ASP.NET Core's web server, receives it and creates an HttpContext for this request.
HttpContext is the in-memory representation of the current request and its response. It includes information such as:
- the request method and path
- request headers and body
- the response status code, headers, and body
- data such as the selected endpoint and the authenticated user

Middleware processes the request in the order configured in Program.cs. For example, HTTP redirection, CORS, authentication, and authorization can run here, depending on the app's setup.

#### Phase 3: Routing selects the endpoint
Routing compares the request with registered endpoints.
For this request:
- GET matches MapGet
- /api/products/7 matches the group prefix `/api/products` plus the endpoint template `/{productId:int}`
- :int requires the productId segment to be an integer.

If no endpoint is matched, this endpoint's filter would not run.

#### Phase 4: Binding supplies the handler's input
ASP.NET Core converts the captured route value "7" into the handler's parameter: `(int productId)`
The handler receives the integer 7. Parameter binding takes place before the handler is invoked. A route value that cannot satisfy the int constanct wouldn't match this endpoint.

#### Phase 5: The shared filter and handler run
Now the filter attached to the group runs for this selected endpoint.
For the example request, the execution order is
```plaintext
Filter: before handler
Handler: running
Filter: after handler
```
The filter's `next` represents continuing into the endpoint's handler. Once the handler returns the string, the filter continues and returns the result onward.

“After handler” means after the handler returns, not after the client has received the HTTP response.

#### Phase 6: ASP.NET Core sends the response
The handler returned:
```plaintext
Product 7
```
ASP.NET Core turns that result into HTTP response. Web server sends the response back over the network and processing for this requests finishes.

#### Where threads and asynchronous work fit
ASP.NET Core does not permanently assign one thread to each request.
A worker thread runs the request's code while that code is actively doing work. If an operation is waiting for asynchronous I/O - for example, a database call - the request can pause without keeping that worker thread blocked. The thread can work on something else while the database operation is pending.
When the I/O operation finishes, the saved request flow continues, it may continue on the same worker thread or different one. Code that runs after the wait is still part of the same request, even if a different thread runs it.
For example:
```plaintext
Worker thread 1:
    starts handling request A
    reaches an async db operation
    pauses request A without blocking the thread
Worker thread 1:
    can now work on request B
DB operation for request A completes:
    Request A continues on an available worker thread
    handler finishes
    filter's after handler code runs
    response is sent
```

Asynchronous work doesn't automatically create another thread or run the same request's steps in parallel. It lets the request pause while waiting and resume when the operation completes. If the handler returns immediately, the filter may run before, handler, and after on the same thread without pausing at all. Microsoft describes this as the reason async I/O helps ASP.NET Core use its thread pool effectively under concurrent requests.

#### EndpointFilterInvocationContext
This represents the current filter invocation for one request to one endpoint. It gives the filter access to:
- the current HttpContext, through context.HttpContext
- the argument that parameter binding prepared for the endpoint handler, through context.Arguments or context.GetArgument<T>(index).

#### EndpointFilterDelegate
This is a delegate - a value that refers to code the filter can call. Its purpose is to continue the endpoint's execution.
The object? is the result coming back from the handler or the next filter. The filter can return it unchanged, replace it, or skip calling next and return its own result.

## Multiple filters and how their ordering works
When multiple filters are attached to the same endpoint, they wrap one another. The first filter added runs first on the way in, and last on the way out.
```csharp
app.MapGet("/filter-order", () =>
{
    Console.WriteLine("Handler");
    return "Done";
})
.AddEndpointFilter(async (context, next) =>
{
    Console.WriteLine("Before Filter A");

    object? result = await next(context);

    Console.WriteLine("After Filter A");
    return result;
})
.AddEndpointFilter(async (context, next) =>
{
    Console.WriteLine("Before Filter B");

    object? result = await next(context);

    Console.WriteLine("After Filter B");
    return result;
});
```
A request to `GET /filter-order` prints:
```plaintext
Before Filter A
Before Filter B
Handler
After Filter B
After Filter A
```

## Class-based filters with `IEndpointFilter`
So far, we wrote a filter inline next to an endpoint. That works for small, local behavior. If the filter logic should be reusable or is long enough to deserve its own file, put it in a class.

`IEndpointFilter` is an interface: it requires the class to provide an `IvokeAsync` method. ASP.NET Core class that method when a request reaches an endpoint using the filter.

For example
```csharp
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

public sealed class PositiveProductIdFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        int productId = context.GetArgument<int>(0);

        if (productId <= 0)
        {
            return Results.BadRequest("Product ID must be positive.");
        }

        // next(context) returns a ValueTask<object?>. It represents the remaining endpoint-filter pipeline and, ultimately, the handler.
        object? result = await next(context);

        return result;
    }
}
```
Attach it to the endpoint in Program.cs
```csharp
app.MapGet(
    "/api/products/{productId:int}",
    (int productId) => $"Product {productId}")
.AddEndpointFilter<PositiveProductIdFilter>();
```

The filter returns `ValueTask<object?>` because that is what `IEndpointFilter` requires. 

`object?`: what value comes back?
object is broad C# type. A variable of type object can hold value of many types: a string, a response object, or an IResult.
That breadth matters because a filter can be attached to handlers that return different kinds of values. One handler might return a string; another might return a response object. The filter's contract can't declare one specific result type for all handlers, so it uses `object`.

#### Why wrap that value inside ValueTask<T> ?
ValueTask<T> represents an operation that may complete now or later and eventually provide a `T` value. Here `T` is `object?`.

So, `ValueTask<T>` means this filter operation may finish sync or async, and when it finishes, it provides the object or null.

The endpoint filter contract specifically requires InvokeAsync to return ValueTask<object?>. ASP.NET Core also defines EndpointFilterDelegate to return that type.