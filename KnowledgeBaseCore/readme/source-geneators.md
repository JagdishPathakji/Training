# The problem
When the API returns a `Product`, the serializer must know which properties to write:
```csharp
public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
```
- Without source generation, the serializer discovers that information at runtime, which is slower. That discovery at runtime is called reflection. Reflection is a powerful feature of .NET, but it has a performance cost.

- That approach is flexible and works well for many APIs. The problem is that the app needs to discover type information at runtime. This can add processing work. 

# What source generation changes
- A source generator examines `Product` during the build and writes additional C# code that describes how JSON maps to it. 
```plaintext
Without source generation:
App runs → serializer inspects Product → serializer learns about Id and Name

With source generation:
App builds → generator writes code describing Product → serializer uses that code
```

So the problem it solves is: the serializer otherwise depends on discovering JSON type information at runtime. Source generation prepares that information during the build instead. That can reduce runtime work.

It doesn’t mean every API must use source generation. The normal serializer is fine for many applications; source generation matters when its performance is a concern. It’s also useful when the app needs to run in environments that don’t support reflection, such as iOS.