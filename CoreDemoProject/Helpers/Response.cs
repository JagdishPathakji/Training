using System.Net;
using System.Text.Json.Serialization;

namespace CoreDemoProject.Helpers;

public sealed class Response<T>
{
    public bool IsError { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }

    [JsonIgnore]
    // Kept for the API layer to use when choosing the HTTP status
    // [JsonIgnore] prevents it from appearing in the JSON body
    public HttpStatusCode ErrorStatusCode { get; set; }

    public static Response<T> Success(T data)
    {
        return new Response<T>
        {
            IsError = false,
            Data = data
        };
    }

    public static Response<T> Error(string message, HttpStatusCode statusCode)
    {
        return new Response<T>
        {
            IsError = true,
            Message = message,
            ErrorStatusCode = statusCode
        };
    }
}
