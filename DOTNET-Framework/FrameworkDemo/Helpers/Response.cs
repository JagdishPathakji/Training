using System.Net;
using Newtonsoft.Json;

namespace FrameworkDemo.Helpers
{
    /// <summary>
    /// Carries a business operation result to the API controller.
    /// </summary>
    public class Response<T>
    {
        public bool IsError { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
        [JsonIgnore]
        public HttpStatusCode? ErrorStatusCode { get; set; }

        public static Response<T> Success(T data)
        {
            return new Response<T> { IsError = false, Data = data };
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
}
