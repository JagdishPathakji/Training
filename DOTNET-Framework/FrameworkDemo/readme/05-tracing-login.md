# Login Request Tracing

#### Step 1: The browser sends a request
We'll trace this request:
```plaintext
POST api/auth/login
```
`POST` means the browser is sending information to the application. For login, the information is the username or email address and password.

The path `/api/auth/login` tells us this request is for the login part of the API. 

#### Step 2: The browser checks whether it may call the API
Our API allows browser request from `http://localhost:3000`. This is set in `WebApiConfig.cs`. CORS stands for Cross-Origin-Resource-Sharing. "Origin" means the website's address, including its protocol, host, and port. If your browser page and API have different origins, the browser applies CORS rules to decide whether the page may read the API's response.

Because login sends JSON, the browser may first asks the API for permission using an `OPTIONS` request. This is a preflight request: a small check sent before the real request. If the API allows it, the browser then sends the `POST /api/auth/login` request.

CORS is the browser's rule about cross-origin access; it is not the login or password check. 

#### Step 3: Web API finds the login action
The real `POST /api/auth/login` request now reaches the Web API. Its route rule is built from its instructions in `AuthController.cs`:
```csharp
[RoutePrefix("api/auth")]
// on the controller and:
[HttpPost]
[Route("login")]
// on the login method.
```
The prefix supplies the begining of the path, `api/auth`. The method's route supplies `login`. Together they match `/api/auth/login`, and `[HttpPost]` matches the request's POST method.

#### Step 4: The request data becomes a C# object
The login method receives a LoginRequest:
```csharp
public IHttpActionResult Login([FromBody] LoginRequest request)
```
The browser sends the login details in the request body, usually as JSON:
```json
{
  "identifier": "your username or email",
  "password": "your password"
}
```
`[FromBody]` tells Web API to read the request body. Web API uses the JSON fields to create a LoginRequest object and passes it to the method as request.

#### Step 5: Reject missing or invalid details
At the start of Login, the method checks the request:
```csharp
if (request == null)
{
    return BadRequest("Request body is required.");
}

if (!ModelState.IsValid)
{
    return BadRequest(ModelState);
}
```
First, if Web API could not create a LoginRequest from the body, request is null, so the method returns 400 Bad Request.

Then ModelState.IsValid checks the rules written on the LoginRequest fields, such as “identifier is required” and “password is at least 8 characters.” If a rule fails, the method returns 400 with the validation details.

Only a present, valid request continues to the account lookup.

#### Step 6: Find the account
After the request passes validation, the method asks MySQL to find the account whose username or email matches the supplied identifier:
```sql
SELECT user_id, username, email, password_hash
FROM `USER`
WHERE username = @Identifier
   OR email = @Identifier
LIMIT 1;
```
@Identifier is filled with request.Identifier. The query retrieves the account details and saved password hash. It does not retrieve the original password; the app should never store that.

If no account matches, the method returns 401 Unauthorized with a message saying the username/email or password is invalid

#### Step 7: Compare the submitted password
When the account is found, the method reads its saved password_hash from the database. It then checks the submitted password against that hash:
```csharp
bool passwordValid =
    BCrypt.Net.BCrypt.Verify(request.Password, passwordHash);
```
BCrypt is the password-hashing tool this project uses. It checks whether the submitted password matches the saved hash without needing to recover the original password.

If the check fails, the method returns 401 Unauthorized with the same generic message used when no account was found. That way, the response does not reveal whether the username or email exists.

If it succeeds, login continues.

#### Step 8: Load the user'roles
After the password matches, the method looks up the roles assigned to that user:
```csharp
List<string> roles = new List<string>();
```
It starts with an empty list, then queries the user’s role records and adds each role name to the list. For example, the list might contain "Author".

The method needs these roles for the next step: it passes them to the token creator, so later requests can prove which role the signed-in user has.

#### Step 9: Ask the helper to create a token
The login method now calls:
```csharp
string token = JwtTokenHelper.
GenerateToken(
    userId,
    username,
    roles.ToArray());
```
A JWT stands for JSON Web Token. It is a 
signed text token the application gives the user after successful login. The user can send it with later requests to show they have logged in.

This call gives the token helper the user’s ID, username, and roles. The helper creates the token and returns it as text, which is stored in token.

#### Step 10: Inside the `JwtTokenHelper.GenerateToken`
Login calls JwtTokenHelper.GenerateToken(...). Here’s what that helper does, from start to finish.
1.Reads settings from Web.config
It gets the issuer, audience, secret key, and token lifetime. These tell it who is creating the token, who should accept it, how to sign it, and when it expires.
2. Converts the secret key from Base64 text into bytes
Base64 is a way to write binary data as text. The signing library needs the key as bytes, so the helper converts it.
3. Creates the user details to put in the token
These are called claims. In this project, they contain the user’s ID, username, and role or roles. A claim is simply a piece of information the token makes available about the signed-in user.
4. Prepares the token’s signature
The helper uses the secret key and the HMAC-SHA256 signing method to make a signature. The signature lets the application detect if someone has changed the token. It does not hide the token’s contents, so a token should be treated as private.
5. Sets the creation and expiry times
It uses the current UTC time—the common time standard used by computers—and adds the configured number of minutes to get the expiry time.
6. Creates and writes the token
It combines the issuer, audience, user claims, times, and signature into a token. Then it converts the token into text and returns it to Login.

So, the helper’s purpose is: take the verified user’s details, make a signed token with an expiry time, and return that token as text.

After the helper returns the token, `Login` builds an HTTP 200 OK response containing:
- accessToken — the token the user will send with later requests
- tokenType — "Bearer", which tells the caller how to present the token
- expiresIn — how long it lasts, in seconds
- The user’s ID, username, email, and roles
Web API turns that response data into JSON and sends it back to the caller.