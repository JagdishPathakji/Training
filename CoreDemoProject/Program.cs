using CoreDemoProject.BusinessLogic;
using CoreDemoProject.DbCalls;
using CoreDemoProject.Filters;
using CoreDemoProject.Helpers;
using CoreDemoProject.Middlewares;
using CoreDemoProject.Models.DTO;
using CoreDemoProject.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Threading.RateLimiting;
/*
The Problem Behind a Reverse Proxy (IIS / Nginx): When Nginx or IIS forwards a user's request to Kestrel (localhost:5000), Kestrel sees the connection coming from 127.0.0.1 over HTTP instead of the real user! That would break your IP-based Rate Limiter (AuthPolicy would see 127.0.0.1 for everyone and lock out all users together!).
What UseForwardedHeaders Does: Nginx/IIS puts the real info into two headers (X-Forwarded-For = real client IP, X-Forwarded-Proto = https). This middleware reads those headers and updates HttpContext.Connection.RemoteIpAddress and HttpContext.Request.Scheme before Rate Limiting, Auth, and Controllers run.
using Microsoft.AspNetCore.HttpOverrides; simply brings ForwardedHeadersOptions and ForwardedHeaders into scope. 
*/
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

/*
By default,  WebApplication.CreateBuilder(args) logs plain text like: 
    info: Program[0] HTTP GET /weatherforecast started.
`AddJsonConsole` switches the console output to one JSON object per log line.
- options.IncludeScopes = true: Setting it to true adds "Scopes": [{ "CorrelationId": "..." }] to every log JSON.
- options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
Includes a precise timestamp down to milliseconds (.fff) in ISO-8601 format on every log entry.
- options.UseUtcTimestamp = true;
Writes timestamps in UTC instead of local machine time (+05:30), which is standard practice when servers or containers run in different regions.
*/
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true; // Required so CorrelationId from BeginScope appears in logs
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
    options.UseUtcTimestamp = true;
});

/*        Adding Services       */
/*
1. AddControllers(...): Registers Controller routing, Model Binding, Validation
2. options.Filters.Add<ValidationActionFilter>(): Attaches ValidationActionFilter globally to every Controller action, so you don't have to put [TypeFilter(typeof(ValidationActionFilter))] above every controller/method.
3. .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true):
    
By default, [ApiController] runs a built-in hidden filter (ModelStateInvalidFilter) that immediately returns Microsoft's own error format ({ "title": "One or more validation errors occurred.", "status": 400, "errors": {...} }).
  
Setting SuppressModelStateInvalidFilter = true disables that default response so your ValidationActionFilter handles invalid ModelState and returns { "isError": true, "message": "Validation failed.", "data": {...} }.
*/
builder.Services
    .AddControllers(options => options.Filters.Add<ValidationActionFilter>())
    .AddJsonOptions(options =>
    {
        // null = keep C# PascalCase names (IsError, Message, Data, AccessToken)
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
    })
    .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true);

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Bind and validate config at startup so misconfigured secrets fail fast
builder.Services
    .AddOptions<DatabaseOptions>().Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

/* Why Singleton for DbConnectionFactory ? */
// It holds only an immutable string - no per-request data, no logged-in user info, and no open MySqlConnection stored inside it.
// When a service is stateless + thread-safe + holds app-wide config, Singleton is the right choice.
// Technically it would still work as Scoped or Transient, but you'd be wasting memory and CPU.
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
/*
Why not Singleton: User A and User B must not share or overwrite each other's CorrelationId.
Why not Transient: CorrelationIdMiddleware writes CorrelationId into it, and GlobalExceptionMiddleware reads that same value later in the same request. Transient would give GlobalExceptionMiddleware a brand-new empty object!
*/
builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();
/*
Holds only immutable JwtOptions (Issuer, Audience, SecretKey, ExpiryMinutes) and creates local List<Claim> + JwtSecurityToken inside GenerateToken(...).
Thread-safe and stateless → 1 instance for the whole app avoids wasted allocations from Scoped/Transient.
*/
builder.Services.AddSingleton<IJwtTokenHelper, JwtTokenHelper>();
/*
Why Scoped: 1 DbAuth per HTTP request. Clean, isolated per user request, and automatically cleaned up when the request finishes.
Why not Singleton: If DbAuth ever needs something per-request later (like ICorrelationContext or a shared transaction), a Singleton isn't allowed to use Scoped services.
Why not Transient: No need to create a brand-new DbAuth every single time it's injected inside the same request — reusing 1 per request saves memory. 
*/
builder.Services.AddScoped<IDbAuth, DbAuth>();
/*
Why not Singleton: BLAuth uses IDbAuth (Scoped), and ASP.NET Core forbids a Singleton from depending on a Scoped service (it throws a startup error).
Why Scoped (instead of Transient): Standard rule for Business Logic — 1 BLAuth per HTTP request, isolated from other users, without allocating extra copies during the same request. 
*/
builder.Services.AddScoped<IBLAuth, BLAuth>();
builder.Services.AddScoped<IDbAuthor, DbAuthor>();
builder.Services.AddScoped<IBLAuthor, BLAuthor>();
builder.Services.AddScoped<IDbArticle, DbArticle>();
builder.Services.AddScoped<IBLArticle, BLArticle>();
builder.Services.AddScoped<IDbRoleRequest, DbRoleRequest>();
builder.Services.AddScoped<IBLRoleRequest, BLRoleRequest>();

//it basically provides object for that Options with values filled in members and ! at end means it will be not null for sure
JwtOptions jwtSettings = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()!;

builder.Services
    // Turns on ASP.NET Core authentication and sets "Bearer" as the default scheme
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Plugs in the JWT handler that extracts the token from the header, validates it, and fills HttpContext.User (so User.Identity.Name and [Authorize(Roles = "...")] work).
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            // Is the current UTC time before exp (expiry)?
            ValidateLifetime = true,
            // 	Does the token's signature match your SecretKey ?
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(jwtSettings.SecretKey)),
            // By default, .NET accepts expired tokens for 5 extra minutes (for server clock drift). TimeSpan.Zero makes tokens expire at the exact minute configured.
            ClockSkew = TimeSpan.Zero
        };
    });

/* Validated at boot 
This registers IOptions<CorsOptions> in DI and ensures the app fails fast at startup 
if "Cors:AllowedOrigins" is missing or empty. 
*/
builder.Services
    .AddOptions<CorsOptions>()
    .Bind(builder.Configuration.GetSection(CorsOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

/*
.Get<CorsOptions>() reads "Cors" from appsettings.json, creates a CorsOptions object, 
and fills AllowedOrigins right on that line — because AddCors(...) on the very next 
line needs corsSettings.AllowedOrigins immediately (before builder.Build()). 
*/
CorsOptions corsSettings = builder.Configuration
    .GetSection(CorsOptions.SectionName)
    .Get<CorsOptions>()!;

/*
builder.Services.AddCors(options => ...): Registers ASP.NET Core's CORS services in 
the DI container. 
options.AddPolicy("FrontendPolicy", policy => ...): Defines a named rule set called 
"FrontendPolicy" (matching app.UseCors("FrontendPolicy") in the pipeline).
*/
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(corsSettings.AllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Return standard response on rejection
    options.OnRejected = async (OnRejectedContext context, CancellationToken token) =>
    {
        Response<object> objError = Response<object>.Error(
            "Too many requests, Please try again",
            HttpStatusCode.TooManyRequests
        );

        await context.HttpContext.Response.WriteAsJsonAsync(objError, token);
    };

    // strict sliding window for login/register (per client ip)
    options.AddPolicy("AuthPolicy", (HttpContext httpContext) =>
    {
        string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: clientIp,
            factory: (string _) => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 15,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 2,
                QueueLimit = 0
            }
        );
    });

    // general fixed window for API endpoints (per username if logged in else ip)
    options.AddPolicy("GeneralPolicy", (HttpContext httpContext) =>
    {
        string key = httpContext.User.Identity?.Name
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: key,
            factory: (string _) => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

/*
builder.Services.AddHealthChecks(); → Registers ASP.NET Core's built-in health check service in DI. 
*/
builder.Services.AddHealthChecks();

var app = builder.Build();

// Must run first so every downstream middleware, filter, and error carries a CorrelationId.
app.UseMiddleware<CorrelationIdMiddleware>();
// why after CorrelationMiddleware ?
// If you put GlobalExceptionMiddleware first, CorrelationId wouldn't exist yet when catch runs!
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter(); // After Auth so GeneralPolicy can read User.Identity?.Name!

// scans your Controller classes for Attribute Routes ([Route("...")], [HttpGet("...")], [HttpPost("...")]) and registers all of those endpoints into ASP.NET Core's routing table.
// It only maps attribute-routed controllers (CLAuthController, CLArticleController, etc.).
// If a controller like HomeController has no [Route] / [HttpGet("...")] attributes, MapControllers() ignores it — which is why we add app.MapControllerRoute(...) for Conventional Routing.
app.MapControllers();


// Conventional routing sample: maps /{controller}/{action}/{id?}
// basically prepares route table but only for conventional naming paths 
// name: "default" → Just a label for this route rule in the route table (useful if you ever define multiple conventional routes, e.g., "admin" vs "default").
// {controller=Home} → Matches the Controller class name (without "Controller"). =Home is the default if omitted (/ → HomeController).
// {action=Index} → Matches the method name inside that controller. =Index is the default if omitted (/ or /Home → Index()).
// {id?} → Passes the 3rd segment into the method's id parameter (/Home/Status/42 → id = "42"). The ? makes it optional (/Home/Status → id = null).
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// IBLArticle blArticle → Resolved automatically from DI.
// RequireAuthorization() → Minimal API equivalent of [Authorize] (requires your JWT Bearer token).
app.MapGet("/api/minimal/articles", async (IBLArticle blArticle) =>
{
    Response<List<dtoArticle>> result = await blArticle.GetPublishedArticlesAsync();
    return Results.Ok(result);
}).RequireAuthorization();

/*
app.MapHealthChecks("/health"); → Exposes GET /health, returning 200 OK (Healthy) so load balancers, Docker, Kubernetes, or uptime monitors can ping your app every few seconds to verify it's alive. 
*/
app.MapHealthChecks("/health");

// 1. Triggers ValidateOnStart() on your DatabaseOptions, JwtOptions, and CorsOptions.
// 2. Starts Kestrel listening
// 3. Keeps the program alive (blocking the main thread) to accept HTTP requests until you press Ctrl+C or the server shuts down.
app.Run();