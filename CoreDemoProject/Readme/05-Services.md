# WHAT THIS FILE CONTAINS:
	How Services work

### Why to register the services ?
1. So .NET knows how to create it: If a Controller asks for IBLArticle in its constructor without registration, .NET crashes with "Unable to resolve service for type IBLArticle."
2. To map Interface → Class: Tells .NET "when someone asks for IBLArticle, give them BLArticle" (so you can swap implementations in one line).
3. To control its Lifetime: Tells .NET whether to keep 1 instance forever (Singleton), 1 per HTTP request (Scoped), or a new one every time (Transient).
4. Automatic wiring: .NET automatically builds the full dependency chain (DbConnectionFactory → DbArticle → BLArticle → Controller) without you writing new everywhere.
5. Automatic cleanup: .NET automatically disposes Scoped objects when the HTTP request finishes so you don't leak memory or resources.


### What Happens Step by Step AFTER Registration
1. builder.Build()        ──▶ Turns the Recipe Book (IServiceCollection) into a live Factory (IServiceProvider)
                               + checks for Captive Dependencies (Singleton -> Scoped) in Development

2. app.Run()              ──▶ Runs ValidateOnStart() on DatabaseOptions, JwtOptions, CorsOptions

3. HTTP Request Arrives   ──▶ Creates 1 per-request IServiceScope (HttpContext.RequestServices)

4. Controller Activated   ──▶ DI builds: Singleton (reused) -> Scoped (cached in this request) -> Controller

5. Request Finishes       ──▶ IServiceScope.DisposeAsync() automatically cleans up all Scoped/Transient objects
                               (Singletons stay alive for the next request!)


### What happens if we don't register a service ?
- If you made them static or used new manually, C# would still compile, but you'd lose automatic ILogger<T> / IOptions<T> injection, per-request Scoped sharing (ICorrelationContext), automatic DisposeAsync() cleanup, and easy testing/swapping.