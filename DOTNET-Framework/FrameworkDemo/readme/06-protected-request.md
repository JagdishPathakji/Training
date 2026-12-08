# Step 1
A user has already logged in and received a JWT. Now their browser wants to ask the API for protected data.
The browser prepares an HTTP request, for example:
```plaintext
GET /api/articles
```
This time, it also attaches the JWT to the request. 

# Step 2
The browser sends the token in an HTTP header called `Authorization`:
```plaintext
Authorization: Bearer <token>
```
An HTTP header is extra information attached to a request. `Bearer` means "the person or program carrying this token is presenting it". The token is the proof the app will check. The browser sends this header along with the request for protected data.

# Step 3
The browser sends the request across the network to the computer running your application. There, IIS - Microsoft's web server - receives it.

IIS is the first software in the application's hosting path to receive this web request. It does not yet decide whether the user's token is valid; it passes the request into the application so the configured request-handling steps can process it.

# Step 4
Uptil now we were here:
```plaintext
Browser -> IIS -> ASP.NET
```
Now, Our project has a connector that lets OWIN request-handling code run inside ASP.NET's request path. The connector is the `Microsoft.Owin.Host.SystemWeb` package.

Think of ASPI.NET's request path as a road. The connector lets the request pass through an OWIN checkpoint on that road.

```plaintext
ASP.NET request path -> OWIN checkpoint -> request continues
```

# Step 5
Middleware means a components that gets a chance to inspect a web request and then let it continue.

Our project added one such component to OWIN: JWT authentication component. When the request reaches OWIN, that component gets a chance to look at it.

# Step 6
At application startup, OWIN needs to know which class contains the code that adds middleware. Our `StartUp.cs` begins with:
```csharp
[assembly: OwinStartup(typeof(FrameworkDemo.Startup))]
```
This instruction tells OWIN: "Use the StartUp class in the FrameworkDemo namespace to configure the OWIN components"

This setup happens when the application starts, not every time a request arrives. The class happens to be in a file named `StartUp.cs`; the important part is that the instruction points to the `StartUp` class.

# Step 7
The StartUp class contains this method:
```csharp
public void Configuration(IAppBuilder app)
```
OWIN class this method when application starts. app is the object this method uses to add components to OWIN's request path.

# Step 8: Add JWT checking component to OWIN
In Configuration, our project calls:
```csharp
app.UseJwtBearerAuthentication(
    new JwtBearerAuthenticationOptions
    {
        // settings for checking tokens
    });
```

UseJwtBearerAuthentication adds the JWT-checking component to OWIN’s request path. Bearer means the caller presents a token with the request. This component is responsible for checking that token and, if it is valid, making the caller’s identity available to thThis line adds the component; the settings inside the braces tell it what counts as a valid token.

# Step 9
When the request reaches the JWT components, it checks for an `Authorixation` header in this form:
```plaintext
Authorization: Bearer <token>
```
It reads the token from that header. It does not look up the user’s password or query the database; login already handled that. For a protected request, the browser should send this header.

# Step 10
Your StartUp.cs configures four checks:
    - Issuer: Was the token created by the expected system?
    - Audience: Was it meant for this application?
    - Signature: Was it signed with the secret key this application expects, and has it stayed unchanged?
    - Lifetime: Has it expired?

The application compares the token with the expected settings from Web.config. If a check fails, OWIN cannot treat the request as authenticated. If they all pass, it accepts the identity information carried in the token.

# Step 11
A valid token contains the user’s ID, username, and roles. These pieces of information are called claims.

OWIN reads those claims and makes them available to the application as the request’s signed-in user. This means Web API can tell which user sent the request and which roles the token lists.

At this point, the user’s identity is known. Whether that user may use the requested action is the next check.

# Step 12
After OWIN finishes, the request continues to Web API. Web API matches the URL and request method to a controller action, just as we traced earlier.

For example:
```plaintext
GET /api/articles → ArticlesController.GetAllArticles
```
Now Web API knows which action was requested. Before running it, Web API checks any access rule attached to that action. That is the next step.

# Step 13
Web API now checks the access instruction attached to the selected action.
- [Authorize] means the caller must have a valid signed-in identity.
- [Authorize(Roles = "Author")] means the caller must also have the Author role in that identity.
For example, reading the article list requires a signed-in user. Creating an article requires a signed-in user whose token includes the Author role.

# Other side (No JWT sent)
OWIN still gets a chance to process requests even when the destination action has no [Authorize]. The important difference is that running the JWT component and requiring a valid identity are separate things.
- No token sent: OWIN finds nothing to authenticate and lets the request continue without a signed-in identity.
- Valid token sent: OWIN checks it and makes the user’s identity available. A public action can still run; it simply doesn’t require that identity.
- Invalid token sent: OWIN cannot establish a trusted identity. An action with [Authorize] is then denied. An action without [Authorize] does not require sign-in, so the lack of a trusted identity alone does not block it.

Request reaches OWIN
  → OWIN tries to establish an identity from a token, if provided
  → Web API reaches the action
  → [Authorize] decides whether sign-in is required

# Step 14
If the action’s access rule passes, Web API calls the action method. For GET /api/articles, that is GetAllArticles() in ArticlesController.

The action then does its work—checking the cache, querying MySQL if needed, and preparing the response.
