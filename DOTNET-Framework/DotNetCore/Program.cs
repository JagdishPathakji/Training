/*
DotNetCore.Data - provides MySqlConnectionFactory which creates MySqlConnection object for database access.
DotNetCore.Services - provides ITokenService and JwtTokenService for generating JWT tokens.
System.Security.Claims - provides ClaimTypes, used to configure how name and role claims are read from tokens.
DotNetCore.Repositories - provides IUserRepository and UserRepository for user data access.
Microsoft.IdentityModel.Tokens - provides JWT validation types such as TokenValidationParameters, SymmetricSecurityKey, and SecurityAlgorithms.
Microsoft.AspNetCore.Authentication.JwtBearer - provides JwtBearerDefaults for configuring JWT bearer authentication.
*/
using DotNetCore.Data;
using DotNetCore.Services;
using System.Security.Claims;
using DotNetCore.Repositories;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;

/*
It creates an `WebApplicationBuilder` - an object that holds the configuration and services needed to set up an ASP.NET Core app.

The template calls that object `builder`. The builder is not yet running web server. You'll use it in the next lines to register services, then call `builder.Build()` to create the application.

The rough lifecycle is:
`CreateBuilder -> configure the app -> Build -> map req handlers -> Run`

`WebApplication` is a class supplied by ASP.NET Core. its full type name is: `Microsoft.AspNetCore.Builder.WebApplication`

An ASP.NET Core app needs more than endpoint code. Before it can accept requests, the framework needs to set up things such as:
- Configuration: where app settings come from, such as JSON configuration files, env variables, and command-line args.
- Logging: how the app records information.
- Hosting: how the app starts and manages its lifetime.
- Dependency injection: how the app creates and supplied services that your code needs.
- The web server: By default, ASP.NET Core uses Kestrel, its cross-platform HTTP server.

CreateBuilder creates the builder with sensible defaults for these common needs. You then customize it—for example, by registering controllers, database access, or your own application services.

Without a builder, you would have to assemble more of that infrastructure yourself. The method provides a standard starting point; it does not mean every possible service is already registered.

`args` is the command line argument array provided when the program starts. For example, a program might be launched with an argument like: --urls https://localhost:7001
The builder can use CLI arguments as one source of configuration. That lets a launch command or deployement env influence app settings without changing the source code.

The builder gives access to:
- builder.Services
- builder.Configuration
- builder.Environment
- builder.Logging
Those are ways to register services, read settings, check the current environment, and configure logging.

After this line:
- The builder exists.
- The standard hosting and configuration setup has been created.
- You can add services and customize configuration.
- The application has not been built yet.
- The server is not yet listening for API requests.
*/
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

/*
This line registers the services that let ASP.NET Core use `controller-based APIs`.

The `Services` collection is where the app record which services it needs. `AddControllers()` adds the controller-related services to that collection.

A `service` is an object that provides some capability to the application. Here, the capability is handling API controllers: disconvering controller classes, interpreting their attributes, and supporting their action methods.

Your controller contains classes and attributes, but their existence alone doesn’t tell the application to use the controller system. AddControllers() registers that system so ASP.NET Core can use it when the app is built and receives requests.

`Services` is a property on `WebApplicationBuilder`. Its type is `IServiceCollection`, an interface representing the collection of service registrations for the app. The app collects these registrations before it is built. When the running application needs a service, ASP.NET Core's dependency injection system uses those registrations to provide it.

What does `AddControllers()` register?
It registers the MVC services needed for API controllers, including support for:
- discovering controller classes
- interpreting controller and action attributes such as [ApiController] and [HttpGet]
- binding requests data to action parameters
- running action methods
- formatting actions results as HTTP responses, commonly JSON

It’s a framework-provided extension method: a method that looks like it belongs to builder.Services, even though it is defined in a separate framework class. The ASP.NET Core Web SDK’s implicit usings make the relevant namespace available in this template, so you don’t need to add a using line for it.
*/
builder.Services.AddControllers();

/*
This line registers ASP.NET Core's `OpenAPI document generation` services. OpenAPI is a standard format for describing an HTTP API. The resulting document tells tools and people which routes exists, which HTTP methods they accept, what inputs they expect, and what responses they can return. It is usually represented as JSON.

What does `AddOpenApi` do?
It adds the services needed to generate that document to the application's service collection. The document can be generated from the endpoint information in the app, including controller routes and actions.

This is another extension method: a method provided by ASP.NET Core that appears to be called on builder.Services. It is supplied by the Microsoft.AspNetCore.OpenApi package, which the .NET 10 Web API template includes.

Is this Swagger?
OpenAPI is the description format. Swagger UI is one possible `web interface` that reads an OpenAPI document and lets you browse or try API operations interactively.

ASP.NET Core’s built-in AddOpenApi() support generates the document; it does not include a Swagger UI page.
*/
builder.Services.AddOpenApi();

/*
This calls ASP.NET Core's `AddCors` extension method on the service collection. It registers CORS support and gives us an `options` object to configure the policies the app can use. 

options.AddPolicy defines a named CORS policy and begins the instructions for configuring it.
- AddPolicy adds a CORS policy to the options being configured.
- "FrontendPolicy"  is the name of policy.
- policy is the configuration object for this particular policy.
*/
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
        .WithMethods("GET", "POST", "DELETE", "PUT", "PATCH")
        .WithHeaders("Authorization", "Content-Type");
    });
});

/*
This registers ASP.NET Core's authentication services and selects which authentication scheme the app should use by default. JwtBearerDefaults.AuthenticationScheme is a framework constant with the value "Bearer". It tells ASP.NET Core to use the Bearer scheme when an endpoint needs authentication and the request doesn’t specify another scheme.
*/
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    /*
    This adds the JWT bearer authentication handler to the authentication builder. The handler is the part of ASP.NET Core that will look for a bearer token in an incoming request and validate it. The options parameter gives us a place to configure how that validation works; the following lines set those rules.
    */
    .AddJwtBearer(options =>
    {
        /*
        This creates the set of rules the JWT bearer handler will use to check an incoming token, then assigns those rules to the handler’s TokenValidationParameters option.
        */
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],

            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],

            ValidateIssuerSigningKey = true,
            /*
            This sets the key the handler will use to verify token's signature. `SymmertricSecurityKey` represents a symmetric key. The same secret key is used both to sign the token and to validate it. 
            */
            IssuerSigningKey = new SymmetricSecurityKey(
                /*
                This reads the signing key from configuration and converts it from Base64 text back into the original bytes that SymmetricSecurityKey needs. 
                */
                Convert.FromBase64String(
                    /*
                    The ! tells the C# compiler, “Treat this configuration value as non-null.”
                    */
                    builder.Configuration["Jwt:SigningKey"]!
                )
            ),

            RequireExpirationTime = true,
            ValidateLifetime = true,
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,

            /*
            - ValidAlgorithms is a property on TokenValidationParameters.
            - string[] is an array of strings. Each string names an allowed signing algorithm.
            - SecurityAlgorithms.HmacSha256 is a framework constant whose value is HS256.
            - A JWT includes an algorithm name in its header. With this setting, the handler accepts the token only if its algorithm is HS256. When we write the token-issuing code, it must sign with the same algorithm or validation will fail. 
            */
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
        };
    });

/*
This block registers three authorization policies. Registration defines the rules the app can use later. It does not apply them to a controller or action by itself.
- AddAuthorization(...) adds authorization services and gives you an options object for defining rules.
- AddPolicy(name,...) registers a policy under a specified name.
- RequireRole(role) makes that policy require the authenticated user to have that role.

To apply a registered policy later, an endpoint can use an attribute such as:
    [Authorize(Policy = "AuthorOnly")]
*/
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AuthorOnly", policy => policy.RequireRole("Author"));
    options.AddPolicy("EditorOnly", policy => policy.RequireRole("Editor"));
    options.AddPolicy("ReviewerOnly", policy => policy.RequireRole("Reviewer"));
});

/*
Create one factory instance for the lifetime of the app. The factory holds the configured connection string and creates a new MySQL connection when asked. It does not open a database connection during registration. 
*/
builder.Services.AddSingleton<MySqlConnectionFactory>();
/*
For each HTTP request, provide a `UserRepository` wherever the app asks for `IUserRepository`. This repository uses the factory to query MySQL for the user and their roles. 
*/
builder.Services.AddScoped<IUserRepository, UserRepository>();
/*
For each HTTP request, provide a JwtTokenService wherever the app asks for ITokenService. AuthController asks for that interface and uses the implementation to create the token.
*/
builder.Services.AddScoped<ITokenService, JwtTokenService>();

/*
This line creates the application object from the builder. 

So far, `builder` has collected the services your app needs, including controller support and OpenAPI generation. `Build()` uses those registrations to create a `WebApplication`, which you store in variable named app.

What is WebApplication>
It is an ASP.NET Core class. It represents the configured application that will receive and process HTTP requests. You use it to add middlewares, make routes available, and start the app.

Why call `Build()`?
The builder is the setup stage; the application is the result of that setup.
The service registrations happen before Build(), so the application can be created with those services available. If you try to add services to builder.Services after building, you’re too late to include them in that app.

What does this line not do?
It does not start the web server or begin accepting requests. After this line, app exists, but you still need to configure the request pipeline, map endpoints, and call app.Run().
*/
WebApplication app = builder.Build();

/*
This checks whether the app is running in the `Development` environment. if it is, the app maps an HTTP endpoint that serves its OpenAPI document.

What is an environment?
An environment is a name that tells the app which kind of place it is running in. Common names are:
- Development — when you run and debug the app on your computer.
- Staging — a test environment set up to resemble production.
- Production — the live environment used by customers.
The environment name can affect configuration and which code runs. In this block, it controls whether the OpenAPI document endpoint is available.

Where does Development come from?
When you run the app through Visual Studio, its launch profile typically sets the environment to Development. The profile is configured in Properties/launchSettings.json.

Inside the block:
    app.MapOpenApi();
`MapOpenApi()` adds an HTTP endpoint for retreiving the generated OpenAPI document. With the default settings, its URL is usually: /openapi/v1.json

The OpenAPI document describes the API’s routes and operations. It is separate from the weather endpoint that returns forecast data.

Why only map it in Development?
The template makes the API description available while you’re developing and exploring the app. The document can reveal details about the API, so the template doesn’t expose this endpoint in other environments by default.
*/
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

/*
This adds HTTPS redirection middleware to the application's requests pipeline. 

What does this middleware do?
If the app receives a request over HTTP and knows the corresponding HTTPS addresses, the middleware sends back a redirect response. The response tells the client to repeat the request using HTTPS.

For example:
    Client requests:  http://localhost:5000/WeatherForecast
    App responds:     redirect to https://localhost:7000/WeatherForecast
    Client requests:  https://localhost:7000/WeatherForecast

What does Use... mean here?
In ASP.NET Core, middleware is added to the request pipeline with methods commonly named `Usesomething`. The order of middleware matters because requests pass through the pipeline in that order.

This line adds the redirect middleware at this point in the pipeline. It does not map a route, register a controller, or start the server.
 */
app.UseHttpsRedirection();

/*
This adds CORS middleware to the request pipeline and tells it to apply the named policy we registered earlier. 
Apply the registered CORS policy as requests pass through the app.
*/
app.UseCors("FrontendPolicy");

/*
AddAuthentication(...) registered the authentication services. UseAuthentication() runs the authentication middleware for incoming requests. It checks for a bearer token and, if valid, sets the caller’s identity for the rest of the request.

It must run before authorization so authorization can use that identity when deciding whether the caller may access an endpoint. This line doesn’t make any endpoint require authentication yet; we’ll do that with [Authorize] later.
*/
app.UseAuthentication();

/*
This adds authorization middleware to the requests pipeline. Authorization answers:
- Is this caller allowed to do this?

For example, a rule might allow only users with the `Admin` role to delete a record.

What happens when a requests reaches it?
The middleware checks whether authorization rules apply to the requested endpoint. If the endpoint requires permission, it uses the caller's identity and the applicable rules to decide whether the request can continue.
- If access is allowed, the requests continues though the pipeline.
- If access is denied, the app returns an appropriate HTTP response, usually `403 Forbidden`.

So, the purpose of this line is: enable authorization checks in the request pipeline when endpoints have authorization rules.
*/
app.UseAuthorization();

/*
This lines makes your controller routes available to ASP.NET Core's endpoint routing system. 

What is endpoint routing?
The app needs to match each incoming request to a piece of code that can handle it. For example:
    GET /WeatherForecast
Endpoint routing uses route information to find the matching controller action. MapControllers() tells the app to include routes declared on controller classes and their action methods in that matching process.

What does MapControllers() do that AddControllers() didn’t?
These lines have separate jobs:
builder.Services.AddControllers(); -> Registers the services needed to use controllers.
app.MapControllers(); -> Adds the controllers’ declared routes to the app, so requests can reach their actions.

Registering controller support doesn’t automatically make every controller route reachable; the routes must also be mapped.

Does this line run a controller?
No. It sets up route matching during application startup. The controller action runs later, when an incoming request matches one of the mapped routes.

This line also doesn’t start the server—that happens at app.Run().
*/
app.MapControllers();

/*
This starts the web application's host. The host starts the configured web server - kestrel by default - and keeps the process running so it can receive HTTP requests.

Before this line, Program.cs has configured services, middleware, and routes. The app knows how it should handle requests, but it hasn’t started listening for them yet. Run() starts that listening process.

What happens after Run()?
The app waits for requests at the addresses configured for it. When a request arrives, the server passes it into the application’s request pipeline. The pipeline can run middleware, match a route, and invoke an action such as your controller’s Get() method.

So the purpose of this line is: start the configured web application and keep it listening for requests.
*/
app.Run();