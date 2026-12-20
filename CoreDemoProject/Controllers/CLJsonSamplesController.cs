using System.Text.Json;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreDemoProject.Controllers;

[ApiController]
[Route("api/samples")]
[AllowAnonymous]
public sealed class CLJsonSamplesController : ControllerBase
{
    [HttpPost("polymorphic-blocks")]
    public IActionResult TestPolymorphicBlocks([FromBody] List<dtoPolymorphicBlock> lstBlocks)
    {
        // Prove ASP.NET Core deserialized into the real derived C# classes:
        List<string> lstDetectedTypes = lstBlocks
            .Select(b => $"{b.SequenceOrder}: {b.GetType().Name}")
            .ToList();

        return Ok(Response<object>.Success(new
        {
            DetectedRuntimeTypes = lstDetectedTypes,
            SerializedBlocks = lstBlocks
        }));
    }

    [HttpGet("source-gen")]
    public IActionResult TestSourceGenerator()
    {
        List<dtoArticle> lstSample = new List<dtoArticle>
        {
            new dtoArticle
            {
                ArticleId = Guid.NewGuid(),
                AuthorId = Guid.NewGuid(),
                Title = "Source-Generated JSON Sample",
                CreatedAt = DateTime.UtcNow
            }
        };

        Response<List<dtoArticle>> objResponse = Response<List<dtoArticle>>.Success(lstSample);

        // Compile-time generated serialization (NO runtime reflection)
        string json = JsonSerializer.Serialize(
            objResponse,
            KnowledgeBaseJsonContext.Default.ResponseListdtoArticle);

        return Content(json, "application/json");
    }

    [HttpPost("utf8-summary")]
    public async Task TestUtf8ReaderAndWriter()
    {

        // Creates a temporary in-memory byte container (using frees it when the method exits).
        using MemoryStream buffer = new MemoryStream();
        // Copies the incoming HTTP network stream into buffer asynchronously (required because Utf8JsonReader is a synchronous ref struct and cannot await a network stream directly).
        await Request.Body.CopyToAsync(buffer);


        // (string Title, int BlockCount) is a C# Tuple (ValueTuple<string, int>).
        // Instead of creating a whole extra class just to return 2 values from a private helper method, C# lets you group them in (...)
        // Passes the raw UTF-8 byte[] to our helper and unpacks the 2 returned values.
        (string title, int blockCount) = ParseSummaryWithUtf8Reader(buffer.ToArray());


        //Utf8JsonWriter writes raw UTF-8 JSON bytes straight to Response.Body.
        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "application/json";

        await using Utf8JsonWriter writer = new Utf8JsonWriter(Response.Body);
        // Writes { "isError": false, "message": null, "data": { "title": "...", "blockCount": 2 } } token by token.
        writer.WriteStartObject();
        writer.WriteBoolean("isError", false);
        writer.WriteNull("message");
        writer.WriteStartObject("data");
        writer.WriteString("title", title);
        writer.WriteNumber("blockCount", blockCount);
        writer.WriteEndObject();
        writer.WriteEndObject();

        // Pushes any remaining bytes out of writer's internal buffer into Response.Body.
        // Response starts getting sended right at await writer.FlushAsync(); (or earlier if your JSON exceeds Utf8JsonWriter's internal ~16 KB buffer and auto-flushes).
        await writer.FlushAsync();
    }


    private static (string Title, int BlockCount) ParseSummaryWithUtf8Reader(byte[] utf8Bytes)
    {
    
        Utf8JsonReader reader = new Utf8JsonReader(utf8Bytes);
        string title = string.Empty;
        int blockCount = 0;

        while(reader.Read())
        {
            if(reader.TokenType == JsonTokenType.PropertyName)
            {
                if(reader.ValueTextEquals("title"))
                {
                    reader.Read();
                    title = reader.GetString() ?? string.Empty;
                }
                else if(reader.ValueTextEquals("blocks"))
                {
                    reader.Read(); // Move to StartArray ('[')
                    if(reader.TokenType == JsonTokenType.StartArray)
                    {
                        while(reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                        {
                            if(reader.TokenType == JsonTokenType.StartObject)
                            {
                                blockCount++;
                                reader.Skip(); // Jump over this block object without parsing its fields!
                            }
                        }
                    }
                }
            }
        }

        return (title, blockCount);  
    }
}