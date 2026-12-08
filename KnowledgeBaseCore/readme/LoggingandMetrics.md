# Step 1: What are logs, metrics, and traces ?
When an API is running, we can't see everything happening inside it just by looking at its responses. We add ways to observe what it is doing. .NET groups three useful kinds of information under `logs, metrics, and traces`. 

**Logs: What happened in this particular event ?**
A log is a record of an individual event. For example:
	Login failed because the supplied credentials are invalid.
A log can help investigate a particular failure. It can include details such as time, the code area where it happened, and an exception if one occured.
Logs answer: “What happened here?”

**Metrics: How often, how many, or how long ?**
A metric is a numerical measurement collected over time. Examples:
	Login failures during the last 5 minutes: 18
	HTTP request duration: 240ms
	Requests currently being processed: 4
Instead of describing one specific failed login, a metric summarizes many events. It can reveal patterns, such as a sudden increase in failures or slower responses.
Metrics answer: “Is this happening more often? How much? How long?”

**Traces: Where did this request spend its time ?**
A trace follows one request as it travels through parts of the application or between services. For example:
	HTTP Request
		LoginController: 2ms
		LoginService: 8ms
		Database query: 430ms
The request may utimately fail, but the trace shows the most of its time was spent waiting for the database. 
Traces answer: “Where did this particular request go, and where did it spend time?”

**Example Flow**
Suppose users report that login in slow:
1. Metrics show that average request duration has increased.
2. Traces show database queries are taking most of that time.
3. Logs show the specific database error for a failed request.

`Each gives a different view of the situation. Metrics show a pattern, traces follow a request, and logs record events.`



# Step 2: `ILogger<T>`: how code creates a log entry
ILogger<T> is an interface from .NET's logging system. An interface describes operations an object provides. Here, those operation include methods such as `LogInformation` and `LogError`. 

The `T` identifies the class that the logger belongs to. For example, `ILogger<LoginService>` means "a logger associated with LoginService". .NET uses that class's name as the log category - a label that tells us which part of the application produced that entry.

```csharp
using Microsoft.Extensions.Logging;

public sealed class LoginService {

	private readonly ILogger<LoginService> _logger;

	public LoginService(ILogger<LoginService> logger) {
		_logger = logger;
	}

	public void HandleLogin() {
		
		try {
			_logger.LogInformation("Login attempt received");
		}
		catch(Exception) {
			_logger.LogError("Error occured");
		}
	}
}
```

Why don't we need to register `ILogger<LoginService>` ourselves ?
When this runs:
	WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
ASP.NET Core sets up its built-in logging services. Those services include the machinery for creating `ILogger<T>` objects. So we don't need a separate registration for every class that wants a logger.

What happens when DI creates `LoginService` ?
The flow is:
	1. DI sees LoginService's constructor needs ILogger<LoginService>.
	2. DI asks the logging system for a logger categorized as LoginService.
	3. The logging system creates that logger.
	4. DI passes the logger into LoginService's constructor.
	5. The constructor creates the LoginService object and stores the logger.
The LoginService type is known from the compiled code before any LoginService object is created. DI can therefore request a logger for that type first. The logger uses the type name as its category; it doesn't need the service instance. T is supplied in the code as a type argument, and DI uses it to create the correctly categorized logger while constructing the service.



# Step 3: Log levels - How series is this event ?
A log level marks the severity (degree of seriousness) of a log event. .NET provides these 6 common levels, from least severe to most severe:

1. Trace
- Very fine-grained details, often too noisy.
- Entering each step of credential validation.

2. Debug
- Diagnostic detail useful while investigating.
- Login request reached the validation code.

3. Information
- Significant events during normal operation.
- Login completed successfully.

4. Warning
- Something concerning happened, but the app handled it.
- A dependency timed out, but a retry succeeded.

5. Error
- An operation failed; the app can still continue.
- A database operation threw an exception.

6. Critical
- A severe failure that threatens the service's ability to operation.
- The app cannot access a required database and cannot serve requests.

In code, each level has a corresponding method:
```csharp
_logger.LogTrace("Checking login-processing step.");
_logger.LogDebug("Login request reached credential validation.");
_logger.LogInformation("Login completed successfully.");
_logger.LogWarning("A temporary dependency failure was recovered.");
_logger.LogError(exception, "The login database operation failed.");
_logger.LogCritical(exception, "The application cannot access its required database.");
```
Here, exception means an exception object available in the surrounding code.
Calling a logging method submits an event to the logging system, but that doesn't guarantee it will appear in the output.

Each of those six methods has the same four common forms:
Form					Required arguments inside parentheses			Count
Message only			message											1
Exception and message	exception, message								2
Event ID and message	eventId, message								2
Event ID, exception,	eventId, exception, message						3
and message	

Example code:
```csharp
_logger.LogError("The database operation failed.");

_logger.LogError(exception, "The database operation failed.");

_logger.LogError(
    new EventId(3101, "LoginDatabaseFailure"),
    "The database operation failed.");

// 3101 is random event id we choose as per our application convention 
_logger.LogError(
    new EventId(3101, "LoginDatabaseFailure"),
    exception,
    "The database operation failed.");
```

the log event is recorded even when you don’t provide an EventId. An event ID is optional metadata attached to the log entry. Without an event ID, you can still identify the entry by its category, level, message, and any exception. The event ID gives you another way to identify a kind of event consistently.



# Step 4: What is a logging provider ?
Our code calls the logger:
	_logger.LogInformation("Login completed.");
But `ILogger` doesn't decide by itself where that log entry goes. A logging provider is the component that sends log entries to a destination.
```plaintext
LoginService
	-> ILogger<LoginService>
		-> Logging system
			-> Console provider -> console output
			-> Debug provider -> debug output
			-> Another provider -> its configured destination
```
The benefit is that application code uses the same `ILogger` API regardless of where logs go. We don't have to rewrite `LoginService` when we change from console output to a monitoring service.

A provider is added to the logging system during app startup. For example:
	builder.Logging.AddConsole();
This adds the console provider. 



# Step 5: Adding logging providers

#### What is already set up ?
When this runs:
	WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
ASP.NET Core registers its default logging providers. The standard set includes:
- Console : write to the command window.
- Debug : writes through .NET debug output
- EventSource : exposes logging events to .NET diagnostic tools such as dotnet-trace.
- Windows EventLog - writes to Windows Event Log.

So your project already has providers after CreateBuilder. You usually don’t need to add Console again. Registering it again can cause duplicate console log entries.

#### What do `builder.Logging` represent ?
`builder` exposes a property called `Logging`. That property gives us an `ILoggingBuilder` reference. Think of `builder.Logging` as the logging configuration control panel. We can use its methods to tell the application which providers to use and later, how to filter log entries.

```csharp
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
```



# Step 6: What do the built-in providers do ?
Our code still uses the same call:
	_logger.LogInformation("Login Completed");

The configured providers determine where that log entry can appear. We don't change this call to target a provider.

A logging provider takes a log entry created through `ILogger` and sends it to a destination. Our application uses the same logging call regardless of which providers are configured.

Depending on the providers registered, that entry could be sent to console output, Visual Studio’s Debug output, a .NET diagnostic trace, or the Windows Event Log. A provider being registered doesn’t guarantee that you’ll see an entry: filters can exclude it.

Four providers in detail:
1. Console
The Console provider writes to the process's standard output stream. That is usually the terminal or command window when running locally.

On a server, the application may have no visible terminal. A hosting platform can capture the process's output, but that depends on the hosting setup. The console provider itself deos not save logs to a file or database.

Useful for: local development, containers, or a host configured to collect process output.

2. Debug
The Debug provider sends log entries through .NET’s debug output mechanism. When you’re running the app with Visual Studio’s debugger, you can see that output in Visual Studio’s Output window.

This is not the same thing as the Debug log level. Debug is one severity level; the Debug provider is an output destination. The provider can receive entries of different levels, depending on the logging filters.

Useful for: viewing application logs while debugging in Visual Studio.

3. EventSource
The word EventSource here refers to a .NET diagnostics mechanism that publishes events for diagnostic tools to collect. It is different from the Windows Event Log.
The EventSource logging provider adapts ILogger entries into events on an EventSource named Microsoft-Extensions-Logging. A tool such as dotnet-trace can listen for those events and collect them in a trace file.

4. Windows EventLog
The Windows EventLog provider sends entries to the Windows Event Log, a logging system managed by Windows. Administrators can view those entries with Windows’ Event Viewer.



# Step 7: Configure which log entries pass through
A provider can receive a log entry only if the logging system allows it. Filtering decides which entries are worth sending onward.

A logging filter is a rule that decides whether a log entry is allowed to reach a provider. For example, our code may call:
	_logger.LogDebug("Checking the login request");

A filter can let that entry through a console, or reject it so console never receives it.
The filter does not change the application's HTTP response. It controls only whether the log entry is sent to an output destination.

What does a filter examine ?
The usual rules use three pieces of information:
1. Level - how sever the event is.
2. Category - which part of the app made the entry.
3. Provider - where the entry would go, such as Console or Windows EventLog.

A filter rule can use a level and category for all providers, or it can target one provider.

The level is a threshold. Suppose the minimum level is `Information`. It means:
	Allow `Information` and more sever entries. Reject less severe entries.



# Step 8: How to configure logging filters
A logging filter is a rule that decides whether a log entry is allowed to reach a provider. 

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    },
    "Console": {
      "LogLevel": {
        "Default": "Warning",
        "KnowledgeBaseCore.Services": "Information",
        "KnowledgeBaseCore.Services.LoginService": "Debug"
      }
    },
    "Debug": {
      "LogLevel": {
        "Default": "Error",
        "KnowledgeBaseCore.Services.LoginService": "Trace"
      }
    }
  }
}
```
- "Logging" contains logging configuration.
- "LogLevel" contains the general rules, used by providers without their own rules.
- "Console" contains rules just for the Console provider.
- "Debug" contains rules just for the Debug provider.
- Each provider's LogLevel contains rules for categories and severity thresholds. The "Default" rule applies to all categories not listed explicitly.

Once a provider has its own section, use that section’s Default for its unmatched categories. A more specific category rule overrides that provider default. If category prefixes overlap, the longest matching prefix wins.



# Step 9: Structured Logging
A log event can contain two things:
- A human readable message, such as "Login failed for user 42".
- Separate named values, such as userId = 42.

Structured logging means passing the values separately from the message template, so a logging provider can keep those values as fields instead of receiving only one finished text string.

#### Plain text logging
```csharp
string userId = "42";
_logger.LogInformation($"Login successful for user {userId}");
```
The $ tells the C# to interpolate the string: it substitutes the `userId` before calling the logging method. The logger receives a completed message: Login succeeded for user 42.
That is readable, but the logger may no longer know that 42 was the value of a field specifically named `userId`. It just sees the text.

#### Structured logging
```csharp
string userId = "42";
_logger.LogInformation("Login successful for {userId}", userId);
```
- The names make the fields understandable; they do not look up C# variables with matching names. The argument order is what connects each value to its placeholder.
Here, the first argument is a message template. The {userId} is a named placeholder. The next argument `userId` supplies its value. The logger can render the same text and a provider that stores structured fields can also store something like:
```
  "message": "Login successful for user 42",
  "userId": "42"
```
That lets you search or group logs by UserId without trying to extract it from a sentence. Microsoft’s logging guidance recommends named placeholders and explains that the values are passed to the logging system separately, so providers can store them as fields.



# Step 10: Logging Exceptions
When an operation fails with an exception, the log should include both:
- A clear message explaining what the application was doing
- The exception object, which contains diagnostic information such as its type, message, and stack trace.

```csharp
try
{
    await userRepository.GetByIdAsync(userId);
}
catch (Exception exception)
{
    _logger.LogError(
        exception,
        "Failed to retrieve user {UserId}.",
        userId);

    throw;
}
```
- LogError is the logging method for an error-level event. This method takes the exception first, followed by the message template and its values.
- throw; rethrows the same exception after logging it. In this example, the catch block records the failure, while the exception continues up the call chain so the application’s normal error handling can respond. If you catch an exception and neither handle it nor rethrow it, the failure may be hidden.



# Step 11: Logging Scopes
Imagine one operation produces several log messages:
```csharp
_logger.LogInformation("Loading order.");
_logger.LogInformation("Checking inventory.");
_logger.LogInformation("Saving order.");
```
When we later see those messages, we may not know which order they belong to. You could add order ID to every message:
```csharp
_logger.LogInformation("Loading order {OrderId}.", orderId);
_logger.LogInformation("Checking inventory for order {OrderId}.", orderId);
_logger.LogInformation("Saving order {OrderId}.", orderId);
```
This works, but we have to repeat the same context in every log call.
A logging scope is a way to attach context to all log entries created within a block of code. The scope can include one or more named values, such as an order ID. All log entries created while the scope is active will include that context automatically.
```csharp
using (_logger.BeginScope("OrderId: {OrderId}", orderId))
{
    _logger.LogInformation("Loading order.");
    _logger.LogInformation("Checking inventory.");
    _logger.LogInformation("Saving order.");
}
```
Conceptually, the logging system can associate each of these events with the same scope value:
```plaintext
Message: Loading order.
OrderId: 814

Message: Checking inventory.
OrderId: 814

Message: Saving order.
OrderId: 814
```
So a scope's purpose is to attach the same contextual information to multiple log events during one operation. A provider that supports and is configured to include scopes can show and store that information with each event. 

What using means here ?
`BeginScope` returns an object that implements `IDisposable`. IDisposable is an interface: a contract saying that an object has a Dispose() method. using calls that method automatically when execution leaves the block. Dispose() tells the logging system: “This scope has ended; stop attaching its context to new log events.”



# Step 12: Correlation IDs
A correlation ID is a unique value that identifies a single operation. It can be used to correlate log entries, traces, and metrics for that operation. For example, when a user makes a request to an API, the API can generate a correlation ID and include it in all log entries related to that request. This allows developers to trace the flow of a request through the system and identify any issues that may arise.

For example,
```plaintext
RequestId=a1: Loading order 814.
RequestId=b2: Loading order 927.
RequestId=a1: Checking inventory for order 814.
RequestId=b2: Checking inventory for order 927.
RequestId=a1: Saving order 814.
RequestId=b2: Saving order 927.
```

#### `HttpContext.TraceIdentifier`: this server’s HTTP request
ASP.NET Core assigns a unique identifier to each HTTP request. That identifier is available in code as `HttpContext.TraceIdentifier`. It can be used as a correlation ID for log entries related to that request. The value is unique only for this server instance; if the request passes through multiple servers, each server will have its own TraceIdentifier.

Imagine your API receives a request and logs:
```plaintext
RequestIdentifier=local-123: Loading user.
RequestIdentifier=local-123: Checking permissions.
RequestIdentifier=local-123: Returning response.
```
Those entries all refer to the same request handled by this API. If your API then calls another service, that other service has its own HttpContext and its own request identifier. local-123 is not automatically the shared ID for that downstream request.

Use this when your concern is: “Which logs came from this request in this ASP.NET Core app?”

#### Activity.TraceId: the overall traced operation, possibly across services
A trace can include work in multiple services. The TraceId identifies that overall trace; individual activities within it have their own span IDs.
Suppose a request travels through an API and then a second service:
```plaintext
API request:       TraceId=trace-abc, local request ID=local-api-123
Second service:    TraceId=trace-abc, local request ID=local-service-456
```
The TraceId can be the same across both services, while each service has its own local TraceIdentifier.

Use this when your concern is: “What happened to this operation as it crossed services?”



# Step 13: Metrics 
Logs record individual events. They're useful when you need details about something that happened: "Request to /api/users failed for user 42."

But suppose you want to answer questions about the application as a whole:
- how many requests arrived this minute ?
- what percentage failed ?
- how long do requests take usually ?
- is the API getting slower over time ?

Metrics solves this by recording measurements in a form that can be aggregated over time. Instead of inspecting each request's full story, we can view totals, rates, averages, or distributions across many requests. 

For example:
	Requests received: 12,450
	Requests failed: 37
	Request duration: most were under 200 ms

#### Metric type
An instrument is an object that records a particular kind of measurement. 
For example, our API may want to measure how how many requests it completes. We create a counter instrument for that measurement. When a request completes, we call the counter to record one more request. The instrument object does not represent one request. We create it once and use it repeatedly to record measurements for many requests. 

Where do `Meter` and instruments come from ?
.NET groups instruments inside a `Meter` object. We create a meter, then ask it to create an instrument.
```csharp
using System.Diagnostics.Metrics;

Meter meter = new Meter("KnowledgeBaseCore");

Counter<long> completedRequestsCounter = meter.CreateCounter<long>("requests.completed");
```
- new Meter("KnowledgeBaseCore") creates a meter named KnowledgeBaseCore. The name is arbitrary, but it should be unique for your application.
- meter.CreateCounter<long>("requests.completed") creates a counter instrument named requests.completed. The name is arbitrary, but it should be unique within the meter. The type argument <long> indicates that the counter will record long integer values.
- The returned counter object is stored in completedRequestsCounter.
- So completedRequestsCounter is the instrument object. Its type is Counter<long>.

How does a request use that instrument ?
When the API completes a request, our code records a measurement through that same counter: completedRequestsCounter.Add(1). The Add method takes a value to record. Here, we add 1 to indicate that one more request has completed. The counter keeps track of the total number of requests completed over time.

Many requests call Add(1) on the same counter object. A metrics collector can gather those measurements and calculate the total number of completed requests or the rate at which they are completing.

#### Three common instruments
1. Counter<T>: a total that only increases
2. UpDownCounter<T>: a total that can increase or decrease
3. Histogram<T>: a collection of measruments that can be used to calculate distributions, averages, and percentiles. (ex: recording values for request duration)

#### ASP.NET Core built-in metrics
ASP.NET Core already contains code that records measurements about the web server and request pipeline. Those measurements are built-in metrics. You don’t have to add a Counter or Histogram call to every controller action to measure basic HTTP request behavior.

For example, the framework records:
- http.server.request.duration — a Histogram of how long incoming HTTP requests take. The measurement is in seconds.
- http.server.active_requests — an UpDownCounter of requests currently being handled. It rises when requests start and falls when they finish.



# Step 14: How metrics, traces and logs work together
Imagine users report that the API has become slow. 

1. Metrics: A dashboard thats shows request duration has increased: many requests are slower than usual.
- Metrics give an aggregated view. They usually don’t explain what happened inside one specific request.

2. A trace shows where one request spend its time
- We inspect a slow request's trace:
HTTP request                         2.1 seconds
  Controller action                  2.1 seconds
    Database call                    1.9 seconds
The trace helps answer: Which part of this request took the time?

3. Logs explain details about those steps
- What specifically happened during that step?
- A log can contain details that aren’t suitable for aggregated metrics, such as a particular failure or operation’s context.

The path:
```plaintext
Metric: Many requests became slow.
       ↓
Trace: This request spent most of its time waiting on the database.
       ↓
Logs: The database call timed out and retried.
```


