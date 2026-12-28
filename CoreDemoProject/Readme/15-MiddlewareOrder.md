# WHAT THIS FILE CONTAINS:
    Study about order of Middlewares

The order of middleware must be as follows:
1. Exception handling
2. HSTS
3. HTTP redirectioon
4. Custom request middleware
5. Static files
6. Routing
7. CORS
8. Authentication
9. Rate limiting
10. Authorization
11. Endpoint execution

### 1. Exception Handler 
Suppose our login endpoint calls `LoginService`, which calls `UserRepository`, and the database operation throws an exception. The exception travels back through the calls that led to the database operation. 

The exception handler needs to wrap the later processing so it can catch exceptions from that processing.


### 2. HSTS 
HSTS stands for HTTP Strict Transport Security.
Suppose a browser has already visited your API over HTTPS. HSTS lets the server tell the browser to use HTTPS for future requests to that host during the configured period. 

HSTS headers are sent over HTTPS. Browsers ignore HSTS headers received over HTTP.

Order between HSTS and HTTPS Redirection does not matter at all. 


### 3. HTTPS Redirection
Suppose the client sends:
```plaintext
http://localhost:5000/api/users/jagdish
```
If redirection is configured, the middleware responds with a redirect to the HTTPS address.
The redirected HTTP request stops at this middleware. The new HTTPS request starts at the begining of the pipeline.

It is placed before authentication and authorization because the intended API traffic should use HTTPS. Otherwise, later middleware could process a request containing credentials over an insecure connection.


### 4. Custom Middleware
Consider a logging middleware. Placing it immediatetly after HTTPS redirection makes sense to log everything happening later. 


### 5. Static Files
Returns an static files of any kind. 

##### Why before routing ?
A public file can be served without selecting a controller action. This is a common arrangement for public static assets.

##### Why before authentication ?
Our `wwwroot` files are public in this arrangement. Static file middleware can finish the request before JWT authentication, authorization and rate limiting run. If a file must require a logged-in user, do not place it in the publicly served `wwwroot` path. Use an appropriately authorized endpoint or a separately designed protected file-serving arrangement.


### 6. Routing
Routing examines the request path and HTTP method, finds a matching endpoint when possible, and makes the selected endpoint and its metadata available to later middleware.

##### Why before rate limiting ?
Our rate limiter needs to the endpoint metadata to find `LoginByIp` or `RegisterByIp`. If UseRateLimiter() runs before routing, it cannot reliably apply your endpoint-specific policies.


### 7. CORS
Your policy allows the browser frontend at:
    http://localhost:3000

##### Why before authentication and authorization ?
A browser may send a preflight request before the actual request. This is usually an `OPTIONS` request asking whether the browser may send a particular method and headers.

A preflight request generally does not carry the bearer token for the actual request. CORS needs to handle the preflight request before authentication and authorization could interfere.

##### Why after routing ?
CORS can use endpoint metadata for endpoint specific CORS policies.


### 8. Authentication
It verifies the JWT if Bearer token is present. the authentication handler checks the token using the configuration you registered in Program.cs. It checks things such as the issuer, audience, lifetime, signing key, and allowed algorithm. If the token is valid, the authenticated identity becomes available through `HttpContext.User`.

##### Why before the rate limiting ?
Our global ratelimiter uses partition such as userId and clientIpAddress. For an authenticated request, it needs the User ID from the validated JWT. If rate limiting ran before authentication, the limiter would generally see an unauthenticated user and choose the IP partition. Your per-user design would not work as intended.


### 9. Rate Limiting
To make a limit on how many request a client can send to server within a specific span of time.

##### Why after routing ?
Routing identifies which endpoint is being requested. Rate limiting can then find the named policy attached to that endpoint. 

##### Why after authentication ?
Our partition id uses the details of authenticated user.

##### Why before authorization ?
if you intentionally want authorization failures to happen first then we can make authorization first there is no strict order here.


## 10. Authorization
Authorization checks whether the current caller may access the selected endpoint.


## 11. Controller mapping and endpoint execution
    `app.MapControllers();`
This registers the endpoints described by your attribute-routed controllers.