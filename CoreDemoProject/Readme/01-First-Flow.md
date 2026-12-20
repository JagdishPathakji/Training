# WHAT THIS FILE CONTAINS:
    How DbOptions and DbConnectionFactory work at the application startup.

Think of it like a 4 - stage pipeline from disk to your database call:
```text
appsettings.json -- (Bind) --> DatabaseOptions -- (ValidateOnStart) --> IOptions<DatabaseOptions> -- (DI) --> DbConnectionFactory
```


### Piece A: `appsettings.json` (The Raw Data)
```json
"ConnectionStrings": {
  "KnowledgeBase": "Server=localhost;Port=3306;Database=knowledge_base;User Id=root;Password=root"
}
```
When WebApplication.CreateBuilder(args) runs on line 1 of Program.cs, .NET automatically reads `appsettings.json` (and `appsettings.Development.json` and environment variables) into `builder.Configuration` (an in-memory dictionary).

### Piece B: DatabaseOptions.cs (The C# Blueprint)
```csharp
public sealed class DatabaseOptions {
	public const string SectionName = "ConnectionStrings";

	[Required(ErrorMessage = "ConnectionStrings:KnowledgeBase is required.")]
	public string KnowledgeBase { get; set; } = string.Empty;
}
````
This is just a plain C# class whose property name (`KnowledgeBase`) matches the JSON key inside `ConnectionStrings`. 


### Piece C: Program.cs (Wiring + Validation)
Each method in the chain does one specific job:
```csharp
builder.Services
	.AddOptions<DatabaseOptions> // register options system for DatabaseOptions
	.Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName)) // copy JSON "ConnectionStrings" into DatabaseOptions properties
	.ValidateDataAnnotations() // enforce [Required], [Range], etc on DatabaseOptions
	.ValidateOnStart();  // runs validation immediately on startup
```
- `AddOptions<DatabaseOptions>()`: Registers IOptions<DatabaseOptions> inside the DI container. 
- `.Bind(...)`: Reads the "ConnectionStrings" from `appsettings.json` and populates `obj.KnowledgeBase` by matching property names.
- `.ValidateDataAnnotations()`: Tells .NET to check [Required] (and any other attributes like [MinLength], [Range]) before handing DatabaseOptions to anyone.
- `.ValidateOnStart()`: Normally, Options are only bound and validated the first time a class asks for them. ValidateOnStart() forces .NET to validate right when the server boots, so missing config crashes immediately with a clear OptionsValidationException.


### Piece D: DbConnectionFactory.cs (The consumer)
```csharp
public sealed class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(IOptions<DatabaseOptions> options)
    {
        _connectionString = options.Value.KnowledgeBase;
    }

    public MySqlConnection Create()
    {
        return new MySqlConnection(_connectionString);
    }
}
```
- Why IOptions<DatabaseOptions> instead of DatabaseOptions? IOptions<T> is .NET's standard wrapper box around your settings class. Accessing options.Value unboxes the validated DatabaseOptions object.
- Because DbConnectionFactory asks for IOptions<DatabaseOptions> in its constructor, it doesn't know or care whether the value came from appsettings.json, an environment variable, Azure Key Vault, or a unit test — DI injects it automatically.