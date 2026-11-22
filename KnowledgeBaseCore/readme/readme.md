# How a request flows through the API

### Before the requests arrive: startup
1. Program.cs registers the application's controllers, services, and database components with dependency injection.
2. It builds and starts the ASP.NET Core application.
3. Dependency injection knows which concrete classes to provide when a controller or service requests an interface.

### While a request is being handled: request flow
1. ASP.NET Core receives the HTTP request. Middleware handles steps such as HTTPS, authentication, and authorization.
2. Routing selects a controller action. The route and HTTP method determine which action should handle the request.
3. ASP.NET Core prepares the input. It reads route values, query values, headers, and JSON, then binds them to the action's parameters. Request contracts describe the API's expected input.
4. The controller calls a service. The controller handles HTTP concers such as accepting input and choosing the response status and delegates the application logic to a service. Services contain the business logic.
5. The service coordinates the operation. It obtains any needed state through a data-access abstraction, applies the relevant business rules, and decides what work must be completed.
6. Domain logic enforces core rules. Domain types represent the application’s concepts and keep rules that belong to those concepts separate from HTTP and database details.
7. Data access reads or saves information. The service uses an abstraction; a data component implements it and communicates with MySQL.
8. The result returns to the controller. The controller turns the operation’s result into an HTTP response. Response contracts define the JSON shape where needed.
9. ASP.NET Core sends the response. It serializes the response data and writes the HTTP status, headers, and body back to the caller.

### The runtime call path is generally:
`HTTP request → middleware → routing/controller → service → data and domain work → controller → HTTP response`


# How .NET Core processes Request-Response
### 1. The client sends an HTTP request.
A browser, frontend, Postman, or another client sends an HTTP request. It contains information such as:
- Method: GET, POST, PUT, DELETE, and so on.
- Path: /api/products/42
- Query string: includeDetails=true
- Headers: for example, Authorization: Bearer <token>
- Body: often JSON for a POST or PUT.

### 2. A web server receives the request
In a typical local ASP.NET Core project, the web server is kestrel. It listens on the configured address and port, receives network traffic, and parses HTTP into a form the ASP.NET Core application can process.
On your computer, a launch profile may make Kestrel listen at an address such as https://localhost:7260.
In production, a server such as IIS, Ngnix, or Apache can receive requests and forward them to Kestrel, Kestrel then passes the request into the ASP.NET Core pipeline.

### 3. Middleware processes the request
Your application builds a middleware pipeline in Program.cs. Middleware components run in the configured order. Each one can do work, pass the request to the next component, or stop the request and produce a response itself.
For example, a pipeline might contain:
	app.UseHttpsRedirection();
	app.UseCors("FrontendPolicy");
	app.UseAuthentication();
	app.UseAuthorization();
	app.MapControllers();
Middleware order matters. Authentication has to run before authorization because authorization needs to know who the authenticated user is.

### 4. Routing chooses an endpoint
Routing matches the HTTP method and URL to an endpoint. For the example request:
	GET /api/products/42?includeDetails=true
the route attributes match:
- [Route("api/products")] supplies the controller’s route prefix.
- [HttpGet("{id:int}")] says this action handles GET requests with an integer route segment.
So the selected endpoint is ProductsController.Get, and 42 is its route value.

### 5. ASP.NET Core supplies action parameters
For a JSON request body, an input formatter deserializes the JSON into a .NET object, such as a request DTO. ASP.NET Core can also validate the bound data. With [ApiController], invalid model state normally results in an automatic 400 Bad Request before the action runs.

### 6. The controller action runs
Once the route is selected and the parameters are ready, ASP.NET Core calls the controller action.

The action usually coordinates the request: it may call a service, which may call a repository to access the database. Dependency injection supplies those objects to the controller.

### 7. ASP.NET Core creates the response
Suppose the action returns a product object with Ok(product). ASP.NET Core:
1. Sets the HTTP status to 200 OK.
2. Chooses an appropriate response format, typically JSON for a Web API.
3. Serializes the .NET object into JSON.
4. Writes the JSON into the response body and sets relevant headers.

### 8. The response travels back to the client
After endpoint execution, the response goes back through the middleware pipeline. Middleware can inspect or modify it—for example, adding headers—then Kestrel sends it over the network to the client.

The client receives the status code, headers, and body, then decides what to display or do next.