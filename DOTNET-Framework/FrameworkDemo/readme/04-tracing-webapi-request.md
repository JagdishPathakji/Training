# Trace a Web API request
Let's consider the request:
```plaintext
GET /api/articles
```
`GET` means the caller is asking the application to return data. Here, the caller is asking for articles.

Web API needs a rule that tells it which controller and action should handle that path. That rule is called `route`.

Our project registers Web API's route rules during startup. When this request arrives, Web API checks those rules to find a match. 

In `WebApiConfig.cs`, the project has this line:
```csharp
config.MapHttpAttributeRoutes();
```
This tells Web API to look for route rules written directly on controllers and their methods.

For example, an action have an instruction like `[Route("api/articles")]`. This line makes Web API use those instructions when matching incoming URLs.

In `ArticleController.cs`, the article-list action has these instructions:
```csharp
[HttpGet]
[Route("api/articles")]
public IHttpActionResult GetAllArticles()
```
`[Route("api/articles")]` says this action handles the path /api/articles.
`[HttpGet]` says it handles requests made with the GET method.

Just above `GetAllArticles()` is another instruction:
```csharp
[Authorize]
```
It means a caller must be signed in to use this action. In this project, that means the request must include a valid JWT - a signed digital token the application gives you after login.

Web API checks access before running the action's body. If the request is not authorized, the caller receives an "unauthorized" response and `GetAllArticles()` does not run.

If access is allowed, Web API enters the method.

The first path of `GetAllArticles()` looks for a saved copy of this article list:
```csharp
List<Article> cachedArticles =
    ApiCache.Get<List<Article>>(ApiCache.PublishedArticlesListKey);

if (cachedArticles != null)
{
    // Return the saved list
}
```
A cache is a temporary place to keep data so the application can reuse it without asking the database again. Here, the project checks its in-memory cache for previously saved article list.
- if a list is found, `cachedArticles` has that list.
- If no list is found, it is null, meaning, "there is no saved list here, so we need a database call".

#### Consider list is found from cache
If the cache found a list, the method runs:
```csharp
return ResponseMessage(
    HttpCacheHelper.CreatePrivateNoCacheResponse(
        Request, cachedArticles));
```
This builds a response containing the saved list and returns it immediately. return ends GetAllArticles(), so the database-query code below is skipped. It also caches the response with no-cache.

#### Consider list is not found from cache
If the cache did not contain a list, the action continues and gets the list of articles from the database and then returns the response by caching it with http no-cache same as previous after adding the list to the cache for next request.

“no-cache” here tells the client to recheck before reusing its saved response. It does not prevent this application from keeping its own list in memory.

#### Turning DB rows into Articles objects
After the query runs, this line checks whether the database has another result row:
```csharp
while(reader.Read())
```
A row is one result from the query—here, one published article. reader.Read() moves to the next row and returns true if there is one. If there are no more rows, it returns false and the loop ends.

At the end a `list of Articles` will be obtained. This stores the completed list in the application’s memory for five minutes. If another request asks for the published article list during that time, the earlier cache check can return this saved list without querying MySQL again.

The action then runs:
```csharp
return ResponseMessage(
    HttpCacheHelper.CreatePrivateNoCacheResponse(
        Request, articles));
```
This creates and returns an HTTP response containing the `articles` list. Web API converts that list into JSON for the caller.

The helper also adds instructions for the caller’s browser or program to recheck before reusing a saved response. That is separate from the application’s own five-minute memory cache.             