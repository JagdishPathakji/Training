# Problem Details in ASP.NET Core
Problem Details is a standard shape for an HTTP error response. The HTTP status code tells the client the broad result - such as 404 or 500 - and the response body explains the error in a consistent format.

Without a standard format, one endpoint might return {"error: "missing"}, another might return {"message":"not found"}, and a third might return an empty body. A client would have to handle each shape differently.

A problem details response could look like this:
```http
HTTP/1.1 404 Not Found
Content-Type: application/problem+json
```
```json
{
	"type": "https://example.com/problems/product-not-found",
	"title": "product not found",
	"status: "404",
	"detail": "No product exists with ID 42",
	"instance": "/api/products/42"
}
```
The fields have specific purposes:
- type identifies the category of problem.
- title gives that problem a short summary.
- status repeats the HTTP status code in the body. 
- detail explains this particular occurence.
- instance identifies the request or occurance associated with the problem.

Problem Details is a response format, not an HTTP status code, an exception, or a validation rule.

### The ASP.NET Core pieces
ASP.NET Core gives us three ways to produce Problem Details response:
1. Results.Problem(...) - an endpoint explicitely returns a particular Problem Details response.
2. UseStatusCodePages() - middleware can add a body to an error response that has a status code but no body, such as an unmatched route returning 401.
3. UseExceptionHandler() - middleware handles an unhandled exception and can produce a Problem Details response.