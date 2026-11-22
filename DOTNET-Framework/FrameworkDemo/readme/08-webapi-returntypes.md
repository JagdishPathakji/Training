# Web API can return a value directly
A web api action can return a normal C# value, such as string:
```csharp
public string Get(int id) {
	
	return "value";
}
```
The method gives web api the string "value". Web API then creates an HTTP response containing that value. For example, it can send the text in the response body.So the action returns data, and Web API turns that data into the web response.



# Web API can return a collection
Our `ValuesController` also has:
```csharp
public IEnumerable<string> Get() {
	
	return new string[] { "value1", "value2" };
}
```
IEnumerable<string> means “a sequence of text values.” Here, the action returns two strings. Web API turns the sequence into response data, typically JSON:
```json
["value1", "value2"]
```
So this is still the direct-data return style, but the data is a collection instead of one value. Say next when you’re ready.



# An action can return nothing
For these methods, body is empty so web api returns HTTP 204 No Content.



# HttpResponseMessage
A web API can return `HttpResponseMessage` when it needs to build the HTTP response directly.

An HTTP response has a status code and can also have headers and a body. Returning `HttpResponseMessage` lets the action set those parts explicitly.

For example, the action could construct a response with status 404 Not Found and no body. Web API sends that response as built; it does not need to infer a response from a returned data object.

That’s what this return type is for: direct control over the HTTP response.



# IHttpActionResult
It lets an action choose a response using Web API’s helper methods, such as:
	Ok(articles);
	NotFound();
	BadRequest("body is required");

Each helper creates a result describing the response. Web API then turns that result into the final HTTP response.

For example, Ok(article) means “return HTTP 200 and include this article.” NotFound() means “return HTTP 404.” This is why IHttpActionResult is useful when an action can return different responses depending on what happens.



# Return model object directly
An API action can also return an object of your own class, such as Article:
```csharp
public Article Get()
{
    return article;
}
```
Here, Article is the return type. Web API takes the object and converts its values into the response body—JSON in this project.