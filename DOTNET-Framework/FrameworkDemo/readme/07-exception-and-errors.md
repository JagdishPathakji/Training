# Step 1: A controller handles its own exception
A local exception handler is a try-catch placed around code in a particular method. For example, `GetAllArticles()` has this shape:
```csharp
try {

	// work for this request
}
catch(Exception) {

	return InternalServerError();
}
```
If an exception happens while the work inside `try` is running, C# jumps to matching `catch`. Here, the controller catches it and chooses an HTTP 500 response.

Because the controller catches the exception, it has handled it locally. That exception does not continue on to the shared Web API exception handler.



# Step 2: what `try` means
`try` marks a section of code that might fail:
```csharp
try {

}
```
In `GetAllArticles()`, that section includes the cache lookup, database query, and response preparation. If those operation complete normally, C# continues after the closing brace of `try` and skips `catch` block.

If an operation throws an exception while this code is running, C# stops the normal path and looks for a matching `catch`.



# Step 3: What `catch` means
A `catch` marks what the program should do if an exception occurs inside the matching `try`:
```csharp
catch(Exception) {
	return InternalServerError();
}
```
`Exception` is the general c# exception class. More specific classes inherit from it. For example:
	MySqlException
	InvalidOperationException

Because this `catch` names the general `Exception` class, it can catch those more specific exceptiont too. Here, the code does not give the caught exception a variable name, so it does not inspect its details; it simply returns an HTTP 500 response.



# Step 4: Why catch an exception locally ?
A controller may catch an exception when it wants to choose the response for that particular request.
For example, GetAllArticles() catches an exception and returns:
	return InternalServerError();

That tells the caller the request failed with HTTP 500. Since the controller caught the exception, it does not reach Web API's shared exception handler.

In other controllers, the code may use a more specific catch, such as catch (MySqlException exception), to handle database failures separately.In other controllers, the code may use a more specific catch, such as catch (MySqlException exception), to handle database failures separately.

So local handling means: this controller method catches the problem and decides what response to return.



# Step 5: An exception leaves the controller action
Our project has a test action in `TestGlobalExceptionController`:
```csharp
public IHttpActionResult Get() {
	
	throw new Exception("This is a test exception");
}
```
throw means “stop this method and signal that something went wrong.” The code creates a general Exception with a message, then throws it.

There is no local try/catch around that line, so this action does not choose the error response itself. The exception travels back to Web API’s shared error-handling stage.



# Step 6: Register the shared exception logger
In `WebApiConfig.cs`, the project registers its logger with Web API:
```csharp
config.Services.Add(
	typeof(IExceptionLogger),
	new GlobalExceptionLogger()
);
```
- config is the Web API settings object passed into `WebApiConfig.Register`. This method is called during startup to configure the Web API.

- .Services is the part of config where Web API keeps shared components that it can call later.

- .Add(...) puts a component into that collection.

- typeof(ILoggerException) tells Web API the kind of job this component handles: logging exceptions.

- new GlobalExceptionLogger() creates an actual instance of this project's logger class. That class follows the `IExceptionLogger` contract by inheriting Web API's `ExceptionLogger` base class and overiding its `Log` method. (That base class already implements the IExceptionLogger interface). It does not run its `Log` method now.


# Step 7: Web API calls `Log`
Our Logger class has this method:
```csharp
public override void Log(ExceptionLoggerContext context)
```
- Log is the method Web API calls when it asks this logger to record an exception.
- override means this class replaces the version of `Log` provided by its parent class, `ExceptionLogger`.
- context is the information Web API passes to the method. It includes the exception details and details about the request where it happened.



# Step 8: What the Logger records
The method in `GlobalExceptionLogger` is:
```csharp
public override void Log(ExceptionLoggerContext context) {
	

	Debug.WriteLine("GLOBAL EXCEPTION LOGGER CALLED");
    Debug.WriteLine("Exception Type: " + context.Exception.GetType().FullName);
    Debug.WriteLine("Exception occurred: " + context.Exception.Message);
    Debug.WriteLine("Stack Trace: " + context.Exception.StackTrace);
}
```
Web API calls `Log` and supplies `context`. Think of `context` as a package of information about the failure. It includes the exception and the request being processed when the exception happened.

Each Debug.WriteLine(...) writes one piece of that information to the debug output—the diagnostic output used while developing or inspecting an app. It does not write to the HTTP response sent to the caller. The lines record a label, the exception’s class name, its message, and its stack trace (the trail of code locations where it traveled).

This logger’s job is to record details. It does not decide the response. Next we’ll examine the separate component that chooses the response for an unhandled Web API exception. The logger does not consume the exception or create the response, so Web API continues to its exception handler.



# Step 9: Register the Exception handler
In `WebApiConfig.Register`, the project registers `GlobalExceptionHandler`:
```csharp
config.Services.Replace(
	typeof(IExceptionHandler),
	new GlobalExceptionHandler()
);
```
- IExceptionHandler is Web API's type for a component that decides what responses to send for an eligible unhandled exception.
- new GlobalExceptionHandler() creates this project's handler.
- Replace(...) tells Web API to use this handler in place of its default one.

So the logger records details; the handler choose the response. Web API supports multiple loggers but one shared handler.



# Step 10: The handler creates the response
Web API calls this method in `GlobalExceptionHandler`:
```csharp
public override void Handle(ExceptionHandlerContext context) {
	
	HttpResponseMessage response = context.Request.CreateResponse(
		System.Net.HttpStatusCode.InternalServerError,
        new
        {
            message = "An unexpected error occurred."
        }
	);

	context.Result = new ResponseMessageResult(response);
}
```

context is the information Web API gives the handler about the failure, including the request and the exception. This method uses context.Request - the request that failed - to create a response for that same request.

The response has two parts:
- Status: InternalServerError, which is HTTP 500. It tells the caller the server could not complete the request.
- Body: a small object containing the message "An unexpected error occurred."

Then this line:
	context.Result = new ResponseMessageResult(response);
gives the response back to Web API as the result to send to the caller.

The caller receives the safe message, while the logger records the detailed exception information for debugging. The handler does not send the stack trace or exception details in its response.