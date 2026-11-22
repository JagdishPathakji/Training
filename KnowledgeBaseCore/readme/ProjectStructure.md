# Program.cs and minimal hosting

### Why do we need `Program.cs` ?
A web application needs to be started and configured before it can handle requests. It needs to know things such as:
	- which services the application can use
	- how incoming requests should be processed
	- which endpoints can handle requests
	- when the web server should start and stop
`Program.cs` is the application's entry point. It configures and starts the web application. In the current hosting model, it usually contains these stages:
```csharp
WebApplicationBuilder builder =
    WebApplication.CreateBuilder(args);

// Register services and configure the application.
WebApplication app = builder.Build();

// Configure request processing and endpoints.
app.Run();
```

### What does `minimal hosting model` mean ?
`minimal` means less startup boilterplate. The application's setup is brought together in Programm.cs without a separate startup class. This model was introduced in .NET 6 and is the pattern used by current ASP.NET Core templates.

It does not mean your application must use Minimal APIs. Minimal hosting is how the app is set up.

Earlier ASP.NET Core applications commonly separated setup into Program.cs and Startup.cs; minimal hosting brings that setup together. In classic ASP.NET on .NET Framework, application startup and Web API configuration commonly used different structures, such as Global.asax and App_Start. The key change is that today’s ASP.NET Core template gives you one clear place to configure the application and its request pipeline.

The minimal hosting model reduces the boilerplate needed to configure and start an ASP.NET Core app, mainly by bringing host and startup configuration together in Program.cs without requiring a separate Startup class.


# Why appsettings.json exists ?
`appsettings.json` is a place to store application settings separately from C# code. For example, settings can control logging levels or specify which hosts the application accepts or database connection strings etc...

It basically holds the values the application can read while it runs. The file is for configuration; it isn’t a place for user data stored by your application.

### How to access values of `appsettings.json` file ?
The usual way is to inject `IConfiguration` into a controller or service. 
WebApplication.CreateBuilder(args) sets up the configuration system and makes IConfiguration available through dependency injection.

Suppose the appsettings.json is as follows:
```json
{
  "AppInfo": {
    "Name": "KnowledgeBaseCore",
    "PageSize": 20
  }
}
```
A controller can read those values as follows:
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

[ApiController]
[Route("api/app-info")]
public sealed class AppInfoController : ControllerBase {
	
	private readonly IConfiguration _config;

	public AppInfoController(IConfiguration config) {
			_config = config;
	  }

    [HttpGet]
	public IActionResult Get() {
	     string? applicationName = _config["AppInfo:Name"];

		 return Ok(applicationName);
	}
}
```
The : notation follows the nested JSON structure:
- "AppInfo" is the outer section.
- "Name" is inside that section.
- So the full key is "AppInfo:Name".

### How configuration files override one another 
`appsettings.json` provides general defaults. ASP.NET Core can then load an environment-specific file such as `appsettings.Development.json` over it.

When running in development, the files are combined by `configuration key`.

ASP.NET Core loads the general JSON file before the environment specific one, so matching values in latter take precedence. 

# What an ASP.NET Core environment means 
An environment is a name that tells the running app which operating context it is in. Common names are:
- Development: while building and debugging the app.
- Staging: a pre-production environment used to check a release.
- Production: the live application used by real users.

### What does the environment affect ?
- Which environment-specific settings file is loaded, such as `appsettings.Development.json`.
- Whether development-only behavior is enabled. For example, `app.Environment.IsDevelopment()` can control whether OpenAPI is mapped.
- Whether User Secrets are loaded. By default, they are loaded in Development.

### How does the app know its environment ?
When your project runs through a Visual Studio launch profile, the `Properties/launchSettings.json` file can set a value such as:
```json
"ASPNETCORE_ENVIRONMENT": "Development"
```
That file configures `local development launches`. It is not deployed with the published application

`Program.cs` file can access the environment value as:
```csharp
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string environmentName = builder.Envrionment.EnvironmentName;
```