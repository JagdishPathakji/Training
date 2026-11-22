## Rate limiting - Step 1: why it exists
An API can become overloaded when it receives more requests than it can handle. Requests might come from a legitimate client sending to many calls, a retry loop, or abusive traffic. Rate limiting lets an application place a limit on how quickly requests are allowed through - for example, 60 requests per client per minute.

When the limit is excedded, the server can reject a request with `429 Too Many Requests`. The client then knows it has made too many requests within the allowed period.

The limit can protect expensive operations such as report generation or login attempts. ASP.NET Core's rate-limiting middleware providers several algorithms for applying such limits.

### What it controls - and what it doesn't
A rate limit controls requests over time: for example, requests per minute.
A concurrency limit controls how many requests may be running at the same time. That is one ASP.NET Core's built-in limiter types.

Rate limiting is also different from authentication and authorization. Those decide who is making a request and what they may do. Rate limiting decides whether another request is allowed under a configured limit.


## Rate limiting - Step 2: PermitLimit and Window
