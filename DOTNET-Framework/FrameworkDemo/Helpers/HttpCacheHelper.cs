
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace FrameworkDemo.Helpers
{
    public static class HttpCacheHelper
    {
        public static HttpResponseMessage CreatePrivateNoCacheResponse<T>(
            HttpRequestMessage request,
            T content)
        {
            HttpResponseMessage response =
                request.CreateResponse(HttpStatusCode.OK, content);

            // The response may be stored in a private cache, but it must
            // be revalidated before reuse. This is safer for authenticated
            // endpoints than allowing a fresh browser-cache hit to bypass
            // a new request to the API.
            response.Headers.CacheControl = new CacheControlHeaderValue
            {
                Private = true,
                NoCache = true
            };

            return response;
        }
    }
}
