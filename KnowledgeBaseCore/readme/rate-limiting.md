# Rate Limiting

## The problem it solves
An API can receive many requests in a short time. Some may be accidental, such as frontend repeatedly retrying; others may come from a client sending too many requests.

Rate limiting sets a maximum request rate. When a client goes over that limit, the API can reject excess request instead of processing all of them.

For example, imagine a login endpoint allows at most five attempts in one minute:
```plaintext
Attempt 1-5: API processes them
Attempt 6: API rejects it, typically with HTTP 503 Service Unavailable
```
The limit is a rule applied to requests. In ASP.NET Core, rate-limiting middleware enforces that rule in request pipeline. 

#### Distinction:
- Authentication asks who the caller is.
- Authorization asks whether that caller may access something.
- Rate limiting asks whether the caller has sent too many requests in the allowed period.



## What does the rate limiter count ?
Before choosing a rate-limiting algorithm, we need to decide which requests share a limit. 

The simplest option is one shared counter for everyone:

    All callers together: 100 requests per minute

If one caller uses all 100 requests, the next caller may also be blocked. This may sense for protecting a server-wide resource, but it can be unfair to individual users.

Another option is to keep a separate counter for each caller:

    Caller A: upto 100 requests per minute
    Caller B: upto 100 requests per minute

ASP.NET Core calls the key used to separate those counters a partition key. It might be a user ID, an IP address, or another value. Requests with the same key share a counter; requests with different keys have separate counters.



## Fixed-window limiting
A fixed-window divides time into separate, fixed length periods. Each period gets its own request counter.

For example, with a limit of 3 requests per minute:

    10:00:00–10:00:59  → one counter, permits 3 requests
    10:01:00–10:01:59  → counter resets, permits 3 more

After the third request in a window, further request in that same window are rejected, typically with 503 Service Unavailable. When the next window starts, the counter resets.

The periods stay alligned to the clock. This creates a possible burst at the boundary: a caller could send 3 requests just before the minute changes, then 3 more just after. That's 6 requests in a short span, though each minute's fixed window still stayed within its limit.



## Configure a fixed-window policy
ASP.NET Core's rate limiting middleware has a helper for adding a fixed-window policy. Here is a small example:
```csharp
// ASP.NET Core supplies both options objects when it calls the configuration functions.
builder.Services.AddRateLimiter((options) => {
    options.AddFixedWindowLimiter("LoginAttempts", (limiter) => {
        limiter.Permitlimit = 3; // allows three requests per window.
        limiter.Window = TimeSpan.FromMinutes(3); // makes each window one minute long.
        limiter.QueueLimit = 0; // means excess requests are rejected instead of waiting in a queue.
        // Queues don’t increase the allowed request rate. They make some excess requests wait; requests beyond the queue capacity are still rejected.
    })
})
```



## Sliding window limiting
A sliding window limits requests over a period that moves forward as time passes, rather than resetting all at once at a fixed clock boundary.

For example, suppose the limit is three requests over a minute. When one requests arrives, the limiter consider the requests in the preceding minute. Older requests stop counting as they move outside that period.

```plaintext
Request at 12:00:00 → counts until 12:01:00
Request at 12:00:20 → counts until 12:01:20
Request at 12:00:40 → counts until 12:01:40
```

If the limit is three, another request before the oldest counted request expires is rejected. As time moves forward and requests age out of period, permits become available again.

ASP.NET Core’s built-in sliding-window limiter approximates this moving period by dividing it into segments.



## How sliding-window segments work
ASP.NET Core divides the sliding window into segments. As time advances by one segment, the limiter expires the oldest segment and makes its permits available again.

For example, a one-minute window with four segments has 15-second segments:
```plaintext
Window: 60 seconds
SegmentsPerWindow: 4
Each segment: 15 seconds
```
When the window moves forward by 15 seconds, the oldest segment expires. Its requests no longer count toward the current sliding window.

The `SegmentPerWindow` setting controls how many segments are used. 



## Configure the sliding window policy
```csharp
builder.Services.AddRateLimiter((options) => {
    options.AddSlidingWindowLimiter("ApiRequests", (limiter) => {
        limiter.PermitLimit = 20;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.SegmentPerWindow = 4;
        limiter.QueueLimit = 0;
    })
})
```



## Compare fixed and sliding windows
Suppose both policies allow 3 request per minute.

Fixed window: `The count resets at the start of each clock-alligned minute. A caller could send 3 requests just before the boundary and 3 just after it.`

Sliding window: `Requests count against a moving one-minute period. Passing a clock boundary does not reset the whole count at once; permits return as older segments expire.`



## Token bucket limiting
A token bucket has a maximum number of tokens. Each request uses one token. When token runs out, new requests are rejected until tokens are replineshed.

For example, a bucket can hold upto 10 tokens and receive 2 new tokens every second:
```plaintext
Bucket starts with 10 tokens
Each request consumes 1 token
Every second, up to 2 tokens are added
The bucket never holds more than 10 tokens
```
This permits a burst of requests when the bucket is full, then allows requests to continue at the replenishment rate as tokens return.

ASP.NET Core configures this with a token limit, a replenishment period, and how many tokens to add per period:
```csharp
options.AddTokenBucketLimiter("ApiRequests", (limiter) =>
{
    limiter.TokenLimit = 10;
    limiter.TokensPerPeriod = 2;
    limiter.ReplenishmentPeriod = TimeSpan.FromSeconds(1);
    limiter.QueueLimit = 0;
    limiter.AutoReplenishment = true;
});
```



## Concurrency limiting
The limiters we've covered count requests over time. A concurrency limiter answers a different question:

    How many requests may be processing at the same time ?

For example, with a limit of two:
```plaintext
    Request A starts → processing
    Request B starts → processing
    Request C arrives → must wait or be rejected
```
When A or B finishes, its permit is released, and a waiting request can proceed. If the queue is full—or disabled—the excess request is rejected.
```csharp
options.AddConcurrencyLimiter("TwoAtOnce", (limiter) => {
    limiter.PermitLimit = 2;
    limiter.QueueLimit = 0;
});
```


## The response when a service is rejected
`OnRejected` is a callback that ASP.NET Core runs when a request is rejected by the rate limiter.  We can use it to write response body.

```csharp
builder.Services.AddRateLimiter((options)=> {
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async(
        OnRejectedContext context, 
        CancellationToken cancellationToken
    ) => {
        HttpResponse response = context.HttpContext.Response;

        response.StatusCode = Status429TooManyRequests;

        response.ContentType = "text/plain; charset=utf-8";

        await response.WriteAsync("Too Many Requests. Please try again later.", cancellationToken);
    };
});
```
`context` describes the rejected request. Its `HttpContext` gives access to that request's HTTP response. The callback sets the status and content type, then writes the response body.

Because this request is rejected before reaching the endpoint handler, the handler does not run. `OnRejected` handles the response for that request instead.



## Tell client when to retry
An HTTP response can include a `Retry-After` header telling the client how long to wait before trying again.

In the rejection callback from the previous step add:
```csharp
using System.Globalization;
using System.Threading.RateLimiting;
```

```csharp
if(context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter)) {
    response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
} 
```



## Global limiter versus named policy
A named policy applies only to endpoints where you attach it:
```csharp
app.MapGet("/api/reports", GetReports).RequireRateLimiting("ReportPolicy");
```
A global limiter applies to every request that passes through the rate-limiting middleware. We configure it through `GlobalLimiter`; we don't attach it to each endpoint individually.

Conceptually:
```plaintext
Global limiter → applies to all requests
Named policy   → applies only where attached
```
An app can use both. The global limiter runs first; if the endpoint also has a named policy, that policy runs afterwards. 



## Applyying and Disabling rate limiting on an endpoint



## What changes when the app has multiple instances?
Basically we need a shared storage to validate whether request should be served or not for particular partition ID.



## Order of execution
Request<br>
  → routing selects the endpoint<br>
  → rate limiter checks it<br>
      ├── Rejected →    rejection response; filter and handler do   not run<br>
      └── Accepted → continue to endpoint filters → handler → response



## Complete request pipeline
Mentioned order of middleware in `Program.cs` file.