# WHAT THIS FILE CONTAINS:
    Rate limiting code explained

### 1. RejectionStatusCode & OnRejected (What happens when limit is hit)
```csharp
options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
options.OnRejected = async (OnRejectedContext context, CancellationToken token) => { ... };
```
    - Setting 429 sends the standard HTTP Too Many Requests status, and OnRejected writes your standard Response<object> JSON envelope so clients still get "isError": true, "message": "Too many requests...".

### 2. partitionKey (One bucket per user/IP, NOT one global bucket)
```csharp
string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
return RateLimitPartition.GetSlidingWindowLimiter(partitionKey: clientIp, ...);
```
    - Without it, all users on the internet would share one counter — meaning one spammer would lock out every other user!
    - "AuthPolicy" (clientIp): Every IP gets its own independent 5-request counter.
    - "GeneralPolicy" (User.Identity?.Name ?? clientIp): Every logged-in user gets their own 30-request counter (falling back to IP if anonymous).
      (That's also why app.UseRateLimiter() goes after app.UseAuthentication() — otherwise User.Identity?.Name would still be null!)

### 3. CancellationToken
- Suppose a user calls your API, then closes the browser tab or clicks "Cancel" in Postman before the response finishes.
- ASP.NET Core automatically flips the request's CancellationToken (HttpContext.RequestAborted) to "cancelled".
- When you pass token into await WriteAsJsonAsync(objError, token) (or ExecuteReaderAsync(token)), .NET immediately stops writing JSON or cancels the work instead of wasting CPU/memory for a client that already left!