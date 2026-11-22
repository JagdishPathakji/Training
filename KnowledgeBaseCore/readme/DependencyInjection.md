# Dependency Injection (Service Lifetimes [Transient / Scoped / Singleton] )

### What does a service lifetime control ?
When you register a service, you tell the `DI` container two things:
1. What implementation to provide when something requests a service.
2. How to manage that implementation's instance when it provided it.

For example, a controller might request `IUserService`, and `DI` provides an instance of the class registered for `IUserService`. The lifetime rule tells `DI` what to do if that service is requested again: create another instance, or reuse an existing one - and how long to keep it.

An instance is one actual object created from a class. Two instances can have the same class but be separate objects with separate fields and state.

#### What is a "scope" ?
A scope is a boundary within which DI can manage service instances. In an ASP.NET Core web app, the framework creates a scope for each HTTP request. 

So, a lifetime answers: **When a service is requested, which object should DI provide, and how long should DI keep managing it ?**

This exists because services have different needs. One might be inexpensive to create each time. Another might need to be shared. A third might represent work tied to one request. Choosing a lifetime controls that reuse and the instance's management.

The three lifetime names are **Transient, Scoped and Singleton.** 

DI doesn’t create every service object once per HTTP request. It creates an object when something requests that service. Its lifetime then determines whether that object is reused.

- **Transient**: DI creates a new instance each time that service is requested from DI.
- **Scoped**: DI reuses one instance for requests within the same HTTP request; another HTTP request gets a different instance.
- **Singleton**: DI reuses the same instance across the application's requests.


### 1. Transient Lifetime
A Transient service gets a new instance each time the DI container resolves that service. "Resolves" means DI finds the registration and supplies the service to a contructor or method.

In a web API, that does not necessarily mean a new instance for every method call. If a controller receives a transient service in its constructor, it stores that instance and uses it for all its calls during that controller's lifetime.

#### When Transient is useful ?
Transient suits **lightweight** services where independent instances are appropriate - for example, a small formatter, calculator, or helper that doesn't need to preserve shared state between consumers.

It's also useful when you specifically want one consumer's instance to be separate from another consumer's instance. If you instead want one shared instance throughout a single HTTP request, `Scoped` is the lifetime we should go for.

#### How to request the service from DI ?
Imagine a service as follows:
```csharp
public interface IOperationMarker
{
    Guid Id { get; }
}

public sealed class OperationMarker : IOperationMarker
{
    public Guid Id { get; } = Guid.NewGuid();
}
```
First we register it like this:
```csharp
builder.Services.AddTransient<IOperationMarker,OperationMarker>();
```
Now a controller can request it in its constructor.
```csharp
public sealed class ExampleController : ControllerBase
{
    private readonly IOperationMarker _operationMarker;

    public ExampleController(IOperationMarker operationMarker)
    {
        _operationMarker = operationMarker;
    }

    [HttpGet]
    public IActionResult Get()
    {
        return Ok(_operationMarker.Id);
    }
}
```
When ASP.NET Core creates ExampleController, it sees that the constructor needs an IOperationMarker. It asks DI for one. Because it’s registered as Transient, DI creates a new OperationMarker for that resolution.

The controller stores that instance in _operationMarker. Calling Get uses the stored instance; it doesn’t ask DI for another one each time.

In a controller action, we can request a service as a method parameter using [FromServices]:
```csharp
[HttpGet]
public IActionResult Get(
    [FromServices] IOperationMarker operationMarker)
{
    return Ok(operationMarker.Id);
}
```
ASP.NET Core recognizes this as an action parameter that should come from DI. When it runs this action, it asks DI for IOperationMarker. Since that service is Transient, this resolution gets a new instance.

#### Use cases and practical examples
Use when:
1. Small services that need no shared instance
2. Separate consumers need independent object state.
3. A service shouldn’t be shared across a longer-lived scope.

Real world example:
- Request validators: RegisterUserValidator or CreateArticleValidator checks one incoming model when DI resolves it for validation.


### 2. Scoped Lifetime
A `scope` is a boundary in which DI reuses service instances. In an ASP.NET Core API, the framework creates a DI scope for each HTTP request and ends it when the request finishes. 

A scoped service is created the first time that scope requests it, then reused for later resolutions of that service in the same scope. A different request gets a different instance.

#### How that looks in our project
Our UserRepository registration is:
```csharp
builder.Services.AddScoped<IUserRepository, UserRepository>();
```
For one request, the flow is:
```plaintext
GET /api/users begins
  → ASP.NET Core creates request scope A
  → controller requests IUserRepository
  → DI creates UserRepository instance A
  → another service in this request requests IUserRepository
  → DI reuses UserRepository instance A
  → request finishes; scope A ends
```
For the next request, DI creates a new scope and supplies a new UserRepository instance if something requests it:
```plaintext
GET /api/users begins
  → ASP.NET Core creates request scope B
  → DI creates UserRepository instance B
```
Registering a service as Scoped doesn’t mean DI creates it at the start of every request. DI creates it when that request’s scope first needs it. If nothing requests it, no instance is needed.

#### What Scoped is useful for
A Scoped service lets components handling one request share an instance. For example, if both a controller and a service it calls request IUserRepository during the same request, they receive the same scoped repository instance.

#### Common real-world usecases
- Suppose an article endpoint checks whether the current user can edit an article. A Scoped  service can load that user’s permissions once during the request. The authorization check and the article service can both use the same loaded permission data. The next request gets a new instance and checks permissions for that request’s user.


### 3. Singleton Lifetime
A singleton is one service instance shared by all resolutions from the application's DI container. In a web API, that usually means the same object is used across many HTTP requests.

Register it with:
```csharp
builder.Services.AddSingleton<IOperationMarker, OperationMarker>();
```
When something first requests IOperationMarker, DI creates the OperationMarker. Later requests for IOperationMarker get that same object:
```plaintext
HTTP request 1 → instance A
HTTP request 2 → instance A
HTTP request 3 → instance A
```
DI usually creates a registered Singleton the first time it is requested. When the application shuts down, DI disposes it.

#### Concrete examples
- Your OrmLite connection factory: In your project, the Singleton is the IDbConnectionFactory—the configured factory, not a database connection or transaction. Repositories can share the factory while opening their own connections as needed.

- A shared in-memory cache: Multiple requests can use one cache service to read and update cached reference data, such as a list of supported content categories. The cache itself is shared; its contents need intentional keys and expiration rules.

#### Problems to take care of with Singleton Lifetime

##### Problem 1: Reuqest data leaks between users

Suppose a Singleton has a field for the "current user":
```csharp
public sealed class CurrentUser {

    public string? UserId { get; set; }
}
```
Because it's a Singleton, every request shares that same object.

```plaintext
Request A has JWT for user 12
    -> saves "12" in CurrentUser.UserId

Request B has JWT for user 35
    -> saves "35" in that same place

Request A continues
    -> reads UserId
    -> gets "35"
```
Request A could then return user 35's information to the user 12. That's the leak: the Singleton's field is shared, so one request overrides another request's user ID.


##### Problem 2: Concurrent requests corrupt shared state
This is about two requests changing the same Singleton at the same time. The result can be lost or incorrect, even if neither request contains user-specific data.

Imagine a Singleton tracks how many times an article has been viewed:
```csharp
public sealed class ArticleViewController {

    private int _count;

    public int RecordView() {
        _count++;
        return _count;
    }
}
```
It's registered once for the application:
builder.Services.
```csharp
AddSingleton<ArticleViewController>();
```

Suppose the count is 100, and two requests arrive close together.
```plaintext
Request A reads 100 
Request B reads 100
Request A writes 101
Request B writes 101
```
Two views happened, but the counter says `101` instead of `102`. The increment looks like one operation in C#, but it inolves reading, adding and writing. Those steps can overlap between requests. 

Problem 1: request A can see data belonging to request B.
Problem 2: simultaneous requests can overwrite or corrupt shared changes.

The DI container safely shares the Singleton instance; it does not make the Singleton's fields or methods thread-safe. Microsoft calls out thread safety as the responsibility of Singleton implementations. 

For a counter, `Interlocked.Increment` can make the increment atomic. It performs the increment as one indivisble operation, so simultaneous requests can't overwrite each other's updates.
```csharp
using System.Threading;

public sealed class ArticleViewCounter
{
    private int _count;

    public int RecordView()
    {
        return Interlocked.Increment(ref _count);
    }
}
```
Interlocked.Increment updates _count and returns its new value. If two requests call RecordView while the count is 100, one gets 101 and the other gets 102; neither increment is lost.

For more complex shared data, use a suitable thread-safe design—or avoid mutable shared state in the Singleton.


##### Problem 3: A Singleton captures a Scoped service
A Scoped service belongs to one HTTP request. A Singleton lives for the whole application. Putting the Scoped service in the Singleton's constructor causes a lifetime mismatch; the Singleton would hold on to that dependency beyond the request it belongs to.

For example, Imagine an `ArticleService` depends on `IArticleRepository`, which is Scoped:
```csharp
builder.Services.AddScoped<IArticleRepository, ArticleRepository>();
builder.Services.AddSingleton<ArticleService>();
```
When DI creates `ArticleService`, it also needs to supply an `IArticleRepository`. But the Singleton is created at the application level, outside any one HTTP requet's scope.

With scope validation enabled, DI reports this as an error. If validation is off and the Scoped service is resolved from the DI container, it can effectively live as long as the Singleton. Later requests may then share that same repository instance. Any request-specific state or resources it holds can be reused incorrectly. Microsoft specifically advises againsts Scoped services into Singletons. 

For an API service that works with request-scoped repositories, register the services as Scoped too:
```csharp
builder.Services.AddScoped<IArticleRepository, ArticleRepository>();
builder.Services.AddScoped<ArticleService>();
```


##### Problem 4: Same above problem with Transient
The DI serves the object once to Singleton and is used for entire lifetime. Microsoft notes that a Transient dependency captured by a Singleton may need to be thread-safe depending on how the Singleton uses it.


##### Problem 5: A Singleton keeps data or resources alive too long
A Singleton stays reachable through the DI container for the lifetime of the application. Anything it holds in its fields can also stay reachable - and therefor unavailable for garbage collection - as long as Singleton holds it.

e garbage collector can’t reclaim the resources because the Singleton still references them. Under enough load, the application may become slow or run out of memory.

For data that must be cached, use an intentional limit or expiration policy. For request-level resources, keep them within the operation or request that owns them. DI disposes a Singleton it owns when the application shuts down, but that can be a long time to wait for a resource needed only briefly.


### Options pattern

#### Why does it exists ?
Our application alreay has settings, such as JWT issuer, audience, and signing key. With `IConfiguration`, code can read each setting by its key:
```csharp
string? issuer = _configuration["Jwt:Issuer"];
string? audience = _configuration["Jwt:Audience"];
string? signingKey = _configuration["Jwt:SigningKey"];
```
This works, but the service now has to know the exact text of every configuration key. A typo can leave a value missing, and each value is read and checked separately. If several classes need JWT settings, each class may repeat those key names and checks.

The `options pattern` gives a group of related settings a C# class. The configuration section can then be mapped onto that class, and services can receive the typed settings through DI. Microsoft recommends this approach for related configuration values because it groups them by purpose and avoids each consuming class handling raw configuration keys itself.

#### The options class
The options class defines the C# shape of a related group of settings. Its public properties correspond to keys in a configuration section.

For example, the configuration might contain:
```json
{
  "Jwt": {
    "Issuer": "KnowledgeBaseCore",
    "Audience": "KnowledgeBaseClients",
    "AccessTokenMinutes": 15
  }
}
```
The matching C# class could be:
```csharp
public sealed class JwtOptions {
    
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
}
```
The binder will convert the JSON value 15 to an int. The options class itself doesn't read the file or retrieve the values; it's the shape that configuration can be bound to. The section name and class name don’t have to match.

For binding, options classes generally need public read-write properties and a public parameterless constructor.

This class could also receive JWT values from User Secrets or environment variables, as long as those providers supply the corresponding configuration keys.

#### Connect the configuration section to the options class
