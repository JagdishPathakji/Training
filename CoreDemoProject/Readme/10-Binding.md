# WHAT THIS FILE CONTAINS:
    Binding the parameters

[FromRoute]	- URL path segment ({id}) - GetArticle([FromRoute] Guid id)
[FromQuery]	- URL query string (?page=1) - Search([FromQuery] int page = 1)
[FromBody] - JSON body (application/json) - Create([FromBody] dtoCreateArticleRequest req)
[FromHeader] - HTTP request header - Ping([FromHeader(Name = "X-Client-Version")] string? ver)
[FromForm] - Form data / file uploads (multipart/form-data)	Upload - ([FromForm] IFormFile file)
[FromServices] - DI Container (injects a service for just 1 method)	- Check([FromServices] IDbArticle db)