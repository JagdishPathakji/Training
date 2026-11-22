## Attribute Based Routing

### Step 1: What routing does KnowledgeBaseCore uses till now ?
The project uses `attribute routing`. We can tell from two things:
- The controllers/actions have route attributes such as [Route("api/auth")] and [HttpPost("login")].
- Program.cs calls `app.MapControllers()`, which maps controller endpoints defined with attributes.

Those two attributes combine: [Route("api/auth")] supplies the controller’s route prefix, and [HttpPost("login")] adds the action’s path and HTTP method. Together, they describe POST /api/auth/login.

This differs from conventional routing, where a route template is defined centrally in `Program.cs`, often with `MapControllerRoute`, and URL segments conventionally identify the controller and action. That’s commonly used for MVC pages. However, ASP.NET Core’s `[ApiController]` attribute requires attribute routing.

### Step 2: How attribute routes are assembled
In attribute routing, route information is placed on the controller and/or its action. When both provide a path, ASP.NET Core combines them.

```csharp
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    [HttpPost("login")]
    public IActionResult Login()
    {
        // ...
    }
}
```
Read these attributes as:
- `[Route("api/auth")]` sets a route prefix on the controller.
- `[HttpPost("login")]` says the action accepts POST and adds login to that prefix.
Together, they match `POST /api/auth/login`. The controller name `AuthController` and method name `Login` don’t determine that URL; the attributes do.

MapControllers() makes these attribute-defined controller routes available as endpoints.

### Step 3: Combining controller and action routes
A route attribute on the controller gives its action a shared prefix. An action's route template is appended to that prefix.
```csharp
[Route("api/articles")]
public sealed class ArticlesController : ControllerBase
{
    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        // ...
    }

    [HttpPost("search")]
    public IActionResult Search()
    {
        // ...
    }
}
```
The resulting routes are:
    - GET /api/articles/{id}
    - POST /api/articles/search
The braces mean that part of the path is a route parameter.

### Step 4: Route parameters
A route parameter captures part of the URL path. It is written inside braces:
```csharp
[HttpGet("{id}")]
public IActionResult GetById(int id)
{
    // ...
}
```
With the controller prefix [Route("api/articles")], a request to:
```plaintext
GET /api/articles/42
```
matches this action. Routing captures the path segment 42 as the route value named id. ASP.NET Core then binds that value to the action’s int id parameter.

### Step 5: Route Constraints
A route constraint narrows which URL values are allowed to match a route. Put it after a route parameter, separated by a colon:
```csharp
[HttpGet("{id:int}")]
public IActionResult GetById(int id)
{
    // ...
}
```
A route constraint filters routes during route matching. It doesn’t perform the action’s input validation. Microsoft advises against using constraints as validation, because a constraint mismatch gives 404; invalid input to a matched endpoint should generally produce 400 with a useful error.

Constraints can also distinguish routes. For example, "{id:int}" can match a numeric ID route while a different constrained template matches another kind of value. Multiple constraints can be chained, such as "{id:int:min(1)}" for an integer of at least 1.

### Step 6: Built-in route constraints
A constraint goes after a route parameter, separated by :. These are the main built-in constraints in ASP.NET Core 10.

Constraint	    Example	                What it matches
int	            {id:int}	            An integer
long	        {id:long}	            A long integer
bool	        {active:bool}	        true or false
guid	        {id:guid}	            A GUID value
datetime	    {date:datetime}	        A valid date/time value
decimal	        {price:decimal}	        A decimal value
double	        {value:double}	        A double-precision number
float	        {value:float}	        A floating-point number
min(n)	        {age:min(18)}	        An integer at least n
max(n)	        {age:max(120)}	        An integer no greater than n
range(min,max)	{age:range(18,120)}	    An integer within the range
alpha	        {name:alpha}	        Letters a–`z`, case-insensitive
minlength(n)	{name:minlength(3)}	    A string at least n characters long
maxlength(n)	{name:maxlength(30)}    A string no longer than n characters
length(n)	    {code:length(6)}	    A string exactly n characters long
length(min,max)	{code:length(3,10)}	    A string within the specified length
regex(pattern)	{code:regex(...)}	    A string matching a regular expression
    
### Step 7: Optional route parameters
Adding ? makes a route parameter optional:
```csharp
[Route("api/articles")]
public sealed class ArticlesController : ControllerBase
{
    [HttpGet("{id?}")]
    public IActionResult Get(int? id = null)
    {
        return Ok(new { id });
    }
}
```
This action can match both:
- GET /api/articles
- GET /api/articles/42
For the first path, id is null. For the second, it is 42. The action parameter is nullable and defaults to null so it can represent the case where the path segment is absent.
Optional route parameters must come after required route parts.

### Step 8: Default route values
A route parameter can have a default value. If the URL leaves out that segment, routing supplies the default to the action.
```csharp
[Route("api/articles")]
public sealed class ArticlesController : ControllerBase
{
    [HttpGet("{pageNumber:int=1}")]
    public IActionResult Get(int pageNumber)
    {
        return Ok(new { pageNumber });
    }
}
```
Both requests match this action:
- GET /api/articles       → pageNumber is 1
- GET /api/articles/3     → pageNumber is 3
The default is in the route template: {pageNumber:int=1}. If the segment is present, its value is used; if it’s absent, routing supplies 1.

### Step 9: Catch-all route parameters
A catch-all parameter captures the remainder of the URL path, including any later / separators. It’s marked with * or ** before the parameter name, and it must be the final part of the route.

```csharp
[Route("api/files")]
public sealed class FilesController : ControllerBase
{
    [HttpGet("{**filePath}")]
    public IActionResult GetFile(string filePath)
    {
        return Ok(filePath);
    }
}
```

Here, api/files is the controller’s route prefix. The action’s catch-all parameter takes the rest of the path:
- GET /api/files/manuals/dotnet/routing
- filePath = "manuals/dotnet/routing"

What’s the difference between * and **?
For incoming requests, both capture the remaining path. The difference matters when ASP.NET Core generates a URL from a filePath value containing /:
Template	    Value	        Generated path
{*filePath}	    manuals/dotnet	manuals%2Fdotnet
{**filePath}	manuals/dotnet	manuals/dotnet
The single * escapes the slash when generating a URL. The double ** preserves it as a path separator. So for a nested path that needs to remain nested in generated URLs, use **.

### Step 10: Attribute route tokens
```csharp
[Route("api/[controller]/[action]")]
public sealed class ArticlesController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        // ...
    }
}
```
[controller] gets replaced by: Articles
[action] gets replaced by: GetById


## Conventional Based Routing

### Step 1: A route template in Program.cs
Conventional routing defines a shared route pattern in Program.cs. The pattern maps URL segments to controller and action names.

```csharp
// Conventional routes are ordered by the order in which MapControllerRoute is called.
// There can be more than one.
app.MapControllerRoute(
    name: "default", // This is a label for the route, used when the application needs to generate a URL from code.
    pattern: "{controller=Home}/{action=Index}/{id?}" // URL Pattern
);
```
Read the pattern from left to right:
- {controller=Home}: use the first path segment as the controller name; if it's missing, default to Home.
- {action=Home}: use the second segment as the action name; it it's missing, default to Index.
- {id?}: the third segment is an optional value named id.

For example, this URL:
```plaintext
/Products/Details/5
```
conventionally maps to `ProductsController.Details`, with id set to 5. The controller and action names determine the route.

### Step 2: How the names select an action
With this template:
```csharp
"pattern: "{controller=Home}/{action=Index}/{id:int?}");"
```
ASP.NET Core reads the path segments as values for controller, action and id. It then uses the controller and action names to select the method. (id is optional and int data typed constrainted)
```csharp
using Microsoft.AspNetCore.Mvc;

public sealed class ProductsController : Controller
{
    public IActionResult List()
    {
        return Content("Product list");
    }

    public IActionResult Details(int id)
    {
        return Content($"Product ID: {id}");
    }
}
```
These paths resolve as follows:
```plaintext
/                         → HomeController.Index()
/Products                 → return 404 (No Index() present inside Products)
/Products/List            → ProductsController.List()
/Products/Details/5       → ProductsController.Details(id: 5)
```

### Step 3: Multiple route templates and order
An application can register more than one conventional route. Put a specific route before the general default route so the specific pattern gets a chance to match first.

```csharp
app.MapControllerRoute(
    name: "blog",
    pattern: "blog/{slug}",
    defaults: new { controller = "Blog", action = "Article" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

`/blog/my-post` produces the route values:
    controller = Blog
    action     = Article
    slug       = my-post
ASP.NET Core can then select BlogController.Article. The defaults are routing values; they aren’t C# default arguments for the action method.

### Step 4: How to determine type of request
[HttpPost]: HTTP method condition; conventional URL stays in Program.cs.
[HttpPost("save")]: HTTP method plus attribute route template; URL comes from the attribute.

### Step 5: The attribute routing inherits from ControllerBase and Conventional inherits from Controller
Controller actually inherits from ControllerBase.

ControllerBase provides controller features useful for handling HTTP requests, such as Ok(), NotFound(), Request, and User. Controller adds MVC view features such as View() and ViewBag. That’s why API examples commonly inherit from ControllerBase, while MVC pages commonly inherit from Controller.

Either base class can be used with route attributes. A controller using conventional routing typically inherits Controller because it serves views, but it’s the route setup—not Controller inheritance—that makes it conventional.

The important requirement is [ApiController], not ControllerBase: [ApiController] requires attribute routing. Your API controllers use ControllerBase because they return API responses, and [ApiController] requires their routes to be defined with attributes. A controller can inherit Controller and still use attribute routing.

## Action-Parameter binding
```csharp
[HttpPut("{id:int}")]
public IActionResult Update(
    [FromRoute] int id,
    [FromQuery] bool notify,
    [FromHeader(Name = "X-Request-Source")] string source,
    [FromBody] UpdateArticleRequest request,
    [FromServices] IArticleService articleService)
{
    // Use the supplied values.
    return Ok();
}
```

## Route constraints sample
```csharp
using System;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBaseCore.Controllers
{
    [ApiController]
    [Route("api/route-constraints")]
    public sealed class RouteConstraintsController : ControllerBase
    {
        [HttpGet("int/{value:int}")]
        public IActionResult Int(int value) => Ok(value);

        [HttpGet("long/{value:long}")]
        public IActionResult Long(long value) => Ok(value);

        [HttpGet("bool/{value:bool}")]
        public IActionResult Bool(bool value) => Ok(value);

        [HttpGet("guid/{value:guid}")]
        public IActionResult GuidValue(Guid value) => Ok(value);

        [HttpGet("datetime/{value:datetime}")]
        public IActionResult DateTimeValue(DateTime value) => Ok(value);

        [HttpGet("decimal/{value:decimal}")]
        public IActionResult Decimal(decimal value) => Ok(value);

        [HttpGet("double/{value:double}")]
        public IActionResult Double(double value) => Ok(value);

        [HttpGet("float/{value:float}")]
        public IActionResult Float(float value) => Ok(value);

        [HttpGet("min/{value:min(18)}")]
        public IActionResult Min(int value) => Ok(value);

        [HttpGet("max/{value:max(120)}")]
        public IActionResult Max(int value) => Ok(value);

        [HttpGet("range/{value:range(18,120)}")]
        public IActionResult Range(int value) => Ok(value);

        [HttpGet("minlength/{value:minlength(3)}")]
        public IActionResult MinLength(string value) => Ok(value);

        [HttpGet("maxlength/{value:maxlength(12)}")]
        public IActionResult MaxLength(string value) => Ok(value);

        [HttpGet("length/{value:length(6)}")]
        public IActionResult ExactLength(string value) => Ok(value);

        [HttpGet("length-range/{value:length(3,12)}")]
        public IActionResult LengthRange(string value) => Ok(value);

        [HttpGet("alpha/{value:alpha}")]
        public IActionResult Alpha(string value) => Ok(value);

        [HttpGet("regex/{value:regex(^[a-z]+$)}")]
        public IActionResult Regex(string value) => Ok(value);

        [HttpGet("combined/{id:int:min(1)}")]
        public IActionResult Combined(int id) => Ok(id);
    }
}
```