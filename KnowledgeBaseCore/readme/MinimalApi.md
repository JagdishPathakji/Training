# Minimal APIs

### What they are and why they exists
ASP.NET Core gives us two common ways to define HTTP API endpoints:
1. Controller-based APIs - endpoints are methods inside controller classes. This is the style we have used so far.
2. Minimal APIs - endpoints are defined directly in the application setup, usually with calls such as `MapGet` and `MapPost`.

"Minimal" refers to the amount of setup and ceremony needed to define an endpoint. It doesn't mean the API has fewer HTTP capabilities or is only suitable for tiny applications.

Minimal APIs still use ASP.NET Core's routing, dependency injection, middleware, authentication, and response infrastructure. Microsoft describes them as a simplified way to declare API routes and handlers.

#### Compare the two styles
1. A controller endpoint puts the route and request-handling method in a controller:
```csharp
[ApiController]
[Route("api/greetings")]
public sealed class GreetingsController : ControllerBase {
     [HttpGet]
     public string Get() {
          return "Hello!";
      }
}
```
A Minimal API expresses the same basic endpoint as a route mapping:
```csharp
app.MapGet("/api/greetings", () => "Hello!");
```

In both cases, the application defines an endpoint that can handle:
```http
GET /api/greetings
```
The difference is where and how the endpoint is declared.
- With a controller, ASP.NET Core discovers a controller class and its action methods.
- With a Minimal APIs, the `MapGet` call directly registers a route and the code that handles a matching request.

#### Why have Minimal APIs ?
They let us create endpoints without creating a controller class for every group of actions. That can mean less framework structure to navigate, especially for small services or focused endpoints. Controllers remain useful too; Minimal APIs are another way to build APIs, not a requirement to replace controllers. ASP.NET Core supports both approaches.

#### The central idea
A Minimal API endpoint has two essential parts:
```plaintext
HTTP route + handler
```
For example:
```csharp
app.MapGet("/api/greetings", () => "Hello!");
```

### Where `MapGet` goes and what it registers 
A Minimal API endpoint is usually declared in `Program.cs`, after the app is built and before it starts running.

Here's the smallest complete example. 
```csharp
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

WebApplication app = builder.Build();

app.MapGet("/hello", () => "Hello!");

app.Run();
```
`app.MapGet()` 
This call registers a GET endpoint with the application. 
- `app` is the `WebApplication` being configured.
- `MapGet` says this endpoint handles HTTP GET requests.
- "/hello" is the route path the incoming request must match.
- () => "Hello!" is the handler: the ASP.NET Core runs when a matching request selects this endpoint.

The handler is lambda expression, which is a compact way of writing a function. Here it takes no input and produces "Hello!".

This mapping does not send the response immediately when the app starts. It adds the endpoint to the app's endpoint setup. Later, when request arrive, ASP.NET Core routing can match a request to it and run its handler.

`app.Run()` This starts the application so it can receive and process requests. The endpoint must be mapped before startup so it is included in the app's endpoint setup.

### `MapGet`'s three parts
```csharp
app.MapGet("/hello", () => "Hello!");
```
It has three meaningful parts:
1. HTTP method: MapGet
Here, MapGet means that this endpoint can handle a GET request.
A GET request is commonly used to retrieve information. Other methods have corresponding mapping methods:
- app.MapPost(...);
- app.MapPut(...);
- app.MapDelete(...);

2. Route path: "/hello"
The string "/hello" is the path that routing compares with the request path.
This path matches a request whose path is /hello. The URL’s host and scheme are not part of this string.

3. Handler: () => "Hello!"
The handler is the function that runs after routing selects this endpoint. 
```csharp
() => "Hello!"
```
This one takes no inputs, and produce the value "Hello!".
The empty parentheses () indicate that this simple handler has no parameters. The arrow => separates the handler’s inputs from its body. In this example, the body is the string "Hello!".

ASP.NET Core turns that returned string into the HTTP response content. The handler doesn’t run while the app is being configured; it runs when a matching request is processed.

### How a handler's return value becomes the response
In our endpoint, the handler returns a string.
ASP.NET Core interprets that returned value and creates an HTTP response. In this case, the response body contains a string.

A Minimal API handler can return different kinds of values. For example, it can return an object as well.

For a request to `GET /request`, ASP.NET Core serializes the object as JSON. The response body is:
```json
{"message": "Hello!"}
```
Serializing means converting an in-memory object into a format that can be sent in an HTTP response. ASP.NET Core default JSON handling uses `System.Text.Json`.

The handler can also return an explicit result:
```csharp
app.MapGet("/not-found", () => Results.NotFound());
```
Results.NotFound() tells ASP.NET Core to produce an HTTP 404 Not Found response. Results is a framework-provided class with methods for creating common HTTP responses.

### Route parameters - taking value from the URL
A route can contain a parameter placeholder: a named segment whose value comes from the request URL.
```csharp
app.MapGet("/greeting/{name}", (string name) => $"Hello, {name}!");
```

The {name} part of the route is the placeholder. For example, this request:
```http
GET /greeting/Ada
```
matches the route. ASP.NET Core takes Ada from the URL and supplies it to the handler’s name parameter.

### Parameter binding in Minimal APIs
Parameter binding is how ASP.NET Core fills a Minimal API handler’s parameters using information from the request—or a service registered with dependency injection.

```csharp
using Microsoft.AspNetCore.Mvc;

builder.Services.AddScoped<ICommentService, CommentService>();

app.MapPost(
    "/articles/{articleId:int}/comments",
    (
        [FromRoute] int articleId,
        [FromQuery] bool notifyAuthor,
        [FromHeader(Name = "X-Client-Version")] string? clientVersion,
        [FromBody] CreateCommentRequest request,
        [FromServices] ICommentService commentService
    ) =>
    {
        CommentResponse response = commentService.AddComment(
            articleId,
            request,
            notifyAuthor,
            clientVersion);

        return Results.Ok(response);
    });
```
The supporting request and response classes might look like this:
```csharp
public sealed class CreateCommentRequest
{
    public string Text { get; set; } = string.Empty;
}

public sealed class CommentResponse
{
    public int Id { get; set; }
    public int ArticleId { get; set; }
    public string Text { get; set; } = string.Empty;
}
```