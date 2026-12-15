using KnowledgeBaseCore.Contracts.Auth;
using KnowledgeBaseCore.Contracts.MinimalApiDemo;
using KnowledgeBaseCore.Data.Models;
using KnowledgeBaseCore.Data.Repositories;
using KnowledgeBaseCore.Middlewares;
using KnowledgeBaseCore.Services;
using KnowledgeBaseCore.Services.LifetimeDemo;
using KnowledgeBaseCore.Services.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;

using Microsoft.IdentityModel.Tokens;
using ServiceStack.Data;
using ServiceStack.OrmLite;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
/*
contains ASP.NET Core's registration and middleware APIs, including `AddRateLimiter` and `UseRateLimiter`
*/
using Microsoft.AspNetCore.RateLimiting;
/*
contains the limiter algorithms and their options, including `FixedWindowRateLimiterOptions`. 
*/
using System.Threading.RateLimiting;


WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:Issuer");

string jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:Audience");

string jwtSigningKeyBase64 = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:SigningKey");

byte[] jwtSigningKeyBytes = Convert.FromBase64String(jwtSigningKeyBase64);

if (jwtSigningKeyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:SigningKey must decode to at least 32 bytes.");
}

SymmetricSecurityKey jwtSigningKey =
    new SymmetricSecurityKey(jwtSigningKeyBytes);

builder.Services.AddControllers();
/*
This registers the service that can create a standard error response. It doesn’t catch exceptions by itself. 
*/
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .WithMethods("GET", "POST", "DELETE", "PUT", "PATCH")
              .WithHeaders("Authorization", "Content-Type");
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,
                /*
                ClockSkew allows 30 seconds of leeway for small clock differences between the system that created the token and the system validating it. So the time boundary is not treated as perfectly exact to the millisecond.
                */
                ClockSkew = TimeSpan.FromSeconds(30),

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = jwtSigningKey,

                ValidAlgorithms = new[]
                {
                    SecurityAlgorithms.HmacSha256
                },

                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };
    });

/*
This registers the services ASP.NET Core needs to make access decisions for endpoints—for example, whether an action marked [Authorize] or [Authorize(Roles = "Reviewer")] may run. 
*/
builder.Services.AddAuthorization();

/*
It defines the app-wide rule; it does not yet put the rule into the request pipeline.
doing `builder.Services.AddRateLimiter()` means telling ASP.NET Core "When you build and run this application, register the rate-limiting service and configure its rules like this"

A later app.UseRateLimiter() adds the middleware that uses those registered rules as requests pass through the pipeline.
*/
/*
        1. The registration method and its options parameter
            builder.Services.AddRateLimiter((options) => 
- AddRateLimiter is an ASP.NET Core extension method. It registers the rate-limiting services and lets us configure their settings.
- options is a parameter of the lambda we pass to `AddRateLimiter`. We name it options. ASP.NET Core supplies the actual options object when it runs this configuration.
- This lambda runs during application startup. It does not run once per request.
- The code inside the braces sets properties on that options object.


        2. Status code for rejected requests
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
- options is the same configuration object described above.
- RejectionStatusCode tells the limiter which HTTP status code to use when it rejects a request for exceeding its limit.
- StatusCodes.Status429TooManyRequests is a named constant provided by ASP.NET Core. Its numeric value is 429.
- So, when a request is rejected by the limiter, the response is "429 Too Many Requests."

    
        3. The global limiter
                options.GlobalLimiter = 
- GlobalLimiter is a property on the rate-limiter options. Assigning a limiter to it defines a rate limit that applies globally across the app's endpoints.
- "Global" here means that the policy is considered for every request reaching the rate-limiting middleware, subject to the pipeline and endpoint configuration. It does not mean a shared counter across multiple server instances; each app instance keeps it own in-memory counters.
- The right side of this assignment creates the limiter:
        PartitionedRateLimiter.Create<HttpContext,string>()
    This says we want a partitioned limiter:
        - HttpContext is the type of input used to choose that key.
        - string is the type of the partition key.
        
        Our partition choice depends on information about the current request:
            - If the request has an authenticated user, use their user ID.
            - Otherwise, use the request’s client IP address.
        Both pieces of information are accessible through HttpContext
    A partition is a separate counter bucket. In our code, each authenticated user will get a bucket, and anonymous requests will get buckets based on IP address.

        
        4. The httpContext parameter
            (httpContext) => 
- This is a lambda parameter. The name httpContext is ours to choose; the important part is that its type is `HttpContext`, as specified in `Create<HttpContext,string>`.
- When the rate limiting middleware checks a request, it passes that request's HttpContext to this lambda. The lambda uses the context to inspect information about that particular request, such as its authenticated user and remote IP address.
- A HttpContext represents the current HTTP request and its response being prepared for it, along with related connection and user information.
- This lambda is therefore not run just once at startup. It is used later to choose a partition for a request.


        5. Starting without a user ID
            string? userId = null;
- This declares a local variable named `userId`.
- ? says it is allowed to contain `null` meaning no string value.
- starts with no user ID.
- We start with no user ID because a request may be anonymous, or its authenticated identity may not contain the specific ID claim we want.


        6. Checking authentication
            if (httpContext.User.Identity?.IsAuthenticated == true)
- httpContext.User represents the user principal associated with this request. Authentication middleware sets it when it successfully authenticates credentials such as a bearer JWT.
- Identity describes that user’s identity.
- ?. safely accesses IsAuthenticated only if Identity is not null.
- IsAuthenticated tells us whether authentication succeeded.
- Our planned middleware order puts authentication before rate limiting. That allows this check to see the authenticated user for a valid JWT.


        7. Finding the user ID claim
            userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
- This looks for a claim that identifies the user.
- Your token service adds a NameIdentifier claim when creating a JWT. After a valid JWT is authenticated, this code can use that claim to identify the user’s rate-limit bucket.


        8. Getting the client IP address
            string clientIpAddress = httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown";
- httpContext.Connection contains connection information for the current request.
- RemoteIpAddress is the IP address of the remote connection as seen by the app.
- ?.ToString() turns that address into text, if an address is available.
- We use this as a fallback identity when there is no authenticated user ID.


        9. Choosing the partition key
            string partitionKey =
                !string.IsNullOrWhiteSpace(userId)
                    ? $"user:{userId}"
                    : $"ip:{clientIpAddress}";
- The prefixes user: and ip: distinguish the two kinds of keys. For example, a user whose ID is 42 and an IP address text of 42 would still get different keys: user:42 versus ip:42.


        10. Selecting the fixed-window limiter for that key
            return RateLimitPartition.GetFixedWindowLimiter(partitionKey,
- RateLimitPartition is a .NET type that provides methods for creating partitioned limiter entries.
- GetFixedWindowLimiter says this partition uses the fixed-window algorithm.
- The first argument is the key we selected: for example, user:42 or ip:192.0.2.10.
- Now the limiter needs the settings for that partition. That is what the next lambda provides.


        11. The limiter-options factory parameter
            (partitionKey) => new FixedWindowRateLimiterOptions
- This is another lambda, with a parameter also named partitionKey. It is a separate lambda parameter from the earlier local variable with the same name.
- GetFixedWindowLimiter calls this factory when it needs the options for a partition. It supplies the partition key, but this particular factory does not use that parameter; the options are the same for every key.
- new FixedWindowRateLimiterOptions creates the settings object for a fixed-window limiter.

    
        12. Fixed-window settings
- PermitLimit = 60 allows 60 requests in one window for each partition key.
- Window = TimeSpan.FromMinutes(1) makes each window one minute long. TimeSpan represents a duration; FromMinutes(1) creates a one-minute duration.
- QueueLimit = 0 means requests that cannot get a permit are not held in a waiting queue; they are rejected immediately.
- AutoReplenishment = true tells the limiter to automatically replenish permits as new windows begin.

With these settings, an authenticated user gets up to 60 requests per minute in that user’s bucket. Anonymous requests from a given IP share up to 60 requests per minute in that IP’s bucket.
*/
/* we have registered and configured the rate-limiting service.

We have not yet attached the named policies to the login and registration endpoints, and requests won’t be checked until we add the rate-limiting middleware to the pipeline with app.UseRateLimiter(). 
*/
builder.Services.AddRateLimiter((options) =>
{

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>((httpContext) =>
    {
        string? userId = null;

        if(httpContext.User.Identity?.IsAuthenticated == true)
        {
            userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        string clientIpAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        string partitionKey = !string.IsNullOrWhiteSpace(userId) ? $"user:{userId}" : $"ip:{clientIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, (partitionKey) =>
        {
            return new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            };
        });
    });

    /*
    Named policies: are defined by name, such as "LoginByIp", but apply only to endpoints where we explicitly attach that name 
    */
    options.AddPolicy("LoginByIp", (httpContext) =>
    {
        string clientIpAddress =
            httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        string partitionKey = $"login:ip:{clientIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            (partitionKey) => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("RegisterByIp", (httpContext) =>
    {
        string clientIpAddress =
            httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        string partitionKey = $"register:ip:{clientIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            (partitionKey) => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    /*
    OnRejected is a callback: ASP.NET Core calls it when a limiter rejects a request. context is supplied by the rate-limiting middleware and contains information about that rejection, including the request’s HttpContext.
    
    We get the response from HttpContext, set its status to 429, then write a ProblemDetails response body. The ProblemDetails class represents a standard structured format for HTTP API errors. application/problem+json identifies that format in the response’s Content-Type header.

    This callback handles rejection from either the global limiter or a named policy. ASP.NET Core provides OnRejected for customizing the response to rejected requests.

    application/problem+json is an HTTP response Content-Type value. It tells the client:
        “The response body is JSON, and that JSON uses the standard Problem Details format for describing an HTTP error.”

    Where does the cancellation token come from?
        It comes from the second parameter of our rejection callback.
        ASP.NET Core invokes that callback when it rejects a request. It supplies cancellationToken; we didn’t create it. For this callback, ASP.NET Core supplies the token connected to the current request’s     `RequestAborted` signal.
        
         1. The client makes a request.
         2. The rate limiter rejects it, and our callback starts writing the error response.
         3. If the client disconnects before the response is written, the request is aborted.
         4. The token signals that to WriteAsJsonAsync, which can stop the write.

        If the client stays connected, the signal does nothing. It is not included in the JSON body and is not sent to the client. It only controls the asynchronous writing operation.

    WriteAsJsonAsync takes an object, converts it to JSON, and writes that JSON into the HTTP response body. Because writing to a response involves network I/O, it returns a Task that completes when the write finishes. await lets this callback wait for that completion without blocking a thread. 
    */
    options.OnRejected = async (context, cancellationToken) =>
    {
        HttpContext httpContext = context.HttpContext;
        HttpResponse response = httpContext.Response;

        response.StatusCode = StatusCodes.Status429TooManyRequests;

        ProblemDetails problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests",
            Detail = "You have exceeded the request limit. Try again later."
        };

        await response.WriteAsJsonAsync(
            problemDetails, // 	The object to convert into JSON and write into the response body.
            options: null, // 	No custom JSON serialization settings. ASP.NET Core uses its default settings.
            contentType: "application/problem+json", // The label written into the response’s Content-Type header, telling the client the body is Problem Details JSON.
            cancellationToken: cancellationToken); // A signal that lets the JSON-writing operation stop if this request has been aborted.

        /*
        Think of WriteAsJsonAsync as starting a job: write this JSON into the response.

        It returns a Task, which is like a job ticket. The ticket represents that write job; it doesn’t contain the JSON.
        ```csharp
        Task writeJob = response.WriteAsJsonAsync(...);
        await writeJob;
        ```
        - The first line starts the write and keeps its ticket in writeJob.
        - await writeJob means: “Don’t continue this callback until the write job finishes.”

        Usually we combine those lines:
        ```csharp
        await response.WriteAsJsonAsync(...);
        ```
        Here, WriteAsJsonAsync gives await the ticket directly. Task represents the job; await waits for that job to finish without keeping a thread blocked while network I/O is pending.
        */
    };
});

    /*
`builder.Configuration` is the configuration system created by `WebApplication.CreateBuilder(args)`. Calling `GetConnectionString("KnowledgeBase")` looks up the setting named `ConnectionStrings:KnowledgeBase` - the key we added to User Secrets.

The `??` throw handles the case where that setting is missing. Instead of continuing with an empty connection string and failing later in a confusing way, the app stops with a clear error. It checks that the setting exists; it does not check that MySQL server is reachable or that credentials work. Those checks happen later when the app tries to connect to the database.
*/
string connectionString = builder.Configuration.GetConnectionString("KnowledgeBase") ?? throw new InvalidOperationException("Connection string 'KnowledgeBase' not found.");

/*
`IDbConnectionFactory` is an interface. It describes the operations (open db connection, open async connection, etc) the application can request from a database-connection factory.  `OrmLiteConnectionFactory` is a concrete implementation of that interface. It is configured with the connection string and the MySQL dialect provider. The application can use this factory to create database connections as needed. 

What is dependency injection?
A class often needs another object to do its work. That needed object is called a dependency. For example, a class that reads a user records from MySQL needs something that can open a database connection. The database connection factory is a dependency of that class.

Dependency Injection means that a class receives the objects it needs from outside, instead of creating them itself. This makes the class easier to test and maintain. The class does not need to know how to create the dependency; it just needs to know how to use it. In this project, ASP.NET Core has a built-in system that can provide those objects. Injection is the act of passing that needed object into the class. A constructor is one common place for that to happen.

The below code registers which factory ASP.NET Core should supply when something asks for `IDbConnectionFactory`. It also registers the factory as a singleton, which means that the same instance is used throughout the application. This is appropriate because the factory is stateless and thread-safe.

MySqlDialect.Provider tells OrmLite to generate database operations for MySQL. A dialect provider accounts for database-specific SQL details and types.

There is one OrmLiteConnectionFactory object registered under the IDbConnectionFactory interface for this running application. Whenever a class requests IDbConnectionFactory through its constructor, dependency injection supplies that same factory object.

The factory is configured with the connection string and MySQL dialect. It then opens database connections as needed. Those individual connections are separate; the app does not share one open database connection across all requests.
*/
builder.Services.AddSingleton<IDbConnectionFactory>(new OrmLiteConnectionFactory(connectionString, MySqlDialect.Provider));

/*
AddScoped<RoleRepository>() tells dependency injection how long to reuse a RoleRepository object.
- Scoped: one repository instance per HTTP request. A later request gets a new instance.
- Singleton: one repository instance shared across all HTTP requests for the lifetime of the app.
- Transient: a new repository instance each time a dependency requests one.
*/
builder.Services.AddScoped<RoleRepository>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<IPasswordHashingService, BCryptPasswordHashingService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();

builder.Services.AddSingleton<SingletonProbe>();
// race condition within request, but not across requests
builder.Services.AddScoped<ScopedProbe>();
// no race conditions
builder.Services.AddTransient<TransientProbe>();

// For Minimal APIs
/*
This registers Minimal API validation support for the application. It enables ASP.NET Core to check supported validation attributes on Minimal API parameters and request models before the handler runs. 
*/

builder.Services.AddValidation();

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<RequestFlowMiddleware>();
/*
UseRouting() selects the controller action, making its [EnableRateLimiting] policy available.
// middlewares during post processing
*/

app.UseStaticFiles();
app.UseRouting();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers(); // endpoints 

// Minimal API demo
RouteGroupBuilder minimalUsers = app.MapGroup("/api/demo/minimal/users");

// This filter is shared by both endpoints in this group.
minimalUsers.AddEndpointFilter(
    async (
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next) =>
    {
        Console.WriteLine(
            $"Before handler: {context.HttpContext.Request.Method} " +
            $"{context.HttpContext.Request.Path}");

        object? result = await next(context);

        Console.WriteLine("After handler completed.");

        return result;
    });

// GET /api/demo/minimal/users/lookup?username=...
/*
This marks a specific endpoint as requiring authorization. For our GET route, ASP.NET Core checks the request’s identity and authorization before allowing the handler to run. With your JWT setup, the client must send a valid bearer token. 
*/
/*
UseAuthentication() looks for a bearer token and validates it.
If valid, it sets the request’s user identity.
RequireAuthorization() or [Authorize] checks that an authenticated identity exists. 
*/
minimalUsers
    .MapGet("/lookup", GetMinimalUserByUsername)
    .RequireAuthorization();

// POST /api/demo/minimal/users
minimalUsers.MapPost("/", RegisterMinimalUser);

static IResult GetMinimalUserByUsername(
    [FromQuery(Name = "username")]
    [Required]
    [StringLength(100)]
    string username,
    [FromServices] UserRepository userRepository)
{
    UserRecord? user = userRepository.GetByUsername(username.Trim());

    if (user is null)
    {
        return Results.Problem(
            title: "User not found",
            detail: $"No user exists with username '{username}'.",
            statusCode: StatusCodes.Status404NotFound);
    }

    MinimalUserLookupResponse response =
        new MinimalUserLookupResponse
        {
            Username = user.Username,
            Bio = user.Bio,
            CreatedAt = user.CreatedAt
        };

    return Results.Ok(response);
}

static IResult RegisterMinimalUser(
    [FromBody] RegisterRequest request,
    [FromServices] RegistrationService registrationService)
{
    UserRecord createdUser =
        registrationService.Register(request);

    RegisterResponse response = new RegisterResponse
    {
        Username = createdUser.Username,
        Email = createdUser.Email,
        CreatedAt = createdUser.CreatedAt,
        Bio = createdUser.Bio
    };

    // It safely encodes special characters in a URL.
    string location =
        "/api/demo/minimal/users/lookup?username=" +
        Uri.EscapeDataString(createdUser.Username);

    // The parameter order is predefined by the .NET framework
    // 1st argument (uri) → Used to populate the HTTP Location header.
    //2nd argument(value) → Used as the HTTP response body.
    return Results.Created(location, response);
}

/*
 Keeping attribute based routing as fixed for this project for consistency overall.
*/
/*
Conventional routing demo 
1. Match the URL path to the pattern.
conventional-demo matches the literal text in the pattern.
2. Collect route values.
The URL has no action segment, so {action=Index} supplies action = Index. The configured defaults supply controller = ConventionalRoutingDemo.
3. Use those values to find a matching controller action.
ASP.NET Core looks for ConventionalRoutingDemoController and its Index action.
4. Check the HTTP method constraint.
If that action has [HttpGet], the request must be a GET.
*/
app.MapControllerRoute(
    name: "conventionalDemo",
    pattern: "conventional-demo/{action=Index}",
    defaults: new { controller = "ConventionalRoutingDemo" });

// additional
app.Run();