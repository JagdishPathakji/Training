# WHAT THIS FILE CONTAINS:
    Source Generators with JSON 

### 1. How Normal `JsonSerializer` Works ? (Runtime Reflection)
- Normally, when your API returns `Response<List<dtoArticles>>:
    1. At runtime (the first time a request hits that endpoint), `System.Text.Json` uses reflection to scan `Response<T>` and `dtoArticle` property-by-property (ArticleId, Title, etc)
    2. It builds metadata in memory on the fly so it knows how to convert C# -> JSON

The 3 problems with `Runtime Reflection`:
    1. Slower startup & extra memory: Scanning types and building reflection metadata at runtime costs CPU and heap allocations and cold starts.
    2. Breaks Native AOT / Trimming: If you publish a trimmed or Native AOT binary (which removes reflection metadata to make apps tiney and instant-boot), reflection-based `JsonSerializer` crashes at runtime.
    3. Late error discovery: Serialization issues aren't caught until runtime.

### 2. How JSON Source Generators Solve it (Compile-Time Code Gen)
Just like `[LoggerMessage]` generated the logging code when you hit build, `[JsonSerializable(typeof(...))]` on a `partial class` tells the C# compiler:
    "Scan `dtoArticle` and `Response<T>` at compile time, and generate a direct C# read/write code (e.g. write.WriteString("title", value.Title)) into `.g.cs` files"
- Zero runtime reflection for registered types
- Faster first-request and lower memory usage
- Native AOT / Trimming safokay 