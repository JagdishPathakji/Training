using FrameworkDemo.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Http;
using System.Web.Http.Description;
using Swashbuckle.Swagger.Annotations;
using FrameworkDemo.BusinessLogic;
using FrameworkDemo.Models.DTO;
using FrameworkDemo.Caching;
using FrameworkDemo.Helpers;

namespace FrameworkDemo.Controllers
{
    public class CLAuthorController : ApiController
    {
        /// <summary>
        /// Retrieves a list of all registered authors in the knowledge base.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authentication:** Requires a valid JWT Bearer token in the `Authorization` header.
        /// * **Caching:** 
        ///   * Checks the server in-memory cache (`authors:list`) first.
        ///   * On cache miss, queries MySQL (`USER`, `USER_ROLE`, and `ROLE` tables) for users with role 'Author'.
        ///   * Successful results are cached in server memory for 5 minutes.
        /// * **Client Caching:** Returns `Cache-Control: private, no-cache` to require client revalidation.
        /// * **Sorting:** Authors are returned ordered newest first (`created_at DESC`).
        /// </remarks>
        /// <returns>A list of author user profiles.</returns>
        [HttpGet]
        [Route("api/authors")]
        [RequireRole]
        [ResponseType(typeof(Response<List<dtoAuthor>>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "List of authors retrieved successfully.",
            typeof(Response<List<dtoAuthor>>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the supplied JWT token is invalid/expired.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected server error occurred while retrieving authors.")]
        public IHttpActionResult GetAllAuthors()
        {
            try
            {
                // Return the cached list when it is available.
                List<dtoAuthor> cachedAuthors =
                    ApiCache.Get<List<dtoAuthor>>(ApiCache.AuthorsListKey);

                if(cachedAuthors != null)
                {
                    return ResponseMessage(
                        HttpCacheHelper.CreatePrivateNoCacheResponse(
                            Request, Response<List<dtoAuthor>>.Success(cachedAuthors)));
                }

                // Cache miss: retrieve authors from MySQL.
                List<dtoAuthor> authors = BLAuthor.GetAll();

                // Cache the list for five minutes.
                ApiCache.Set(
                    ApiCache.AuthorsListKey,
                    authors,
                    TimeSpan.FromMinutes(5));

                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, Response<List<dtoAuthor>>.Success(authors)));
            }
            catch (Exception)
            {
                return Content(HttpStatusCode.InternalServerError,
                    Response<object>.Error("An unexpected author-list error occurred.", HttpStatusCode.InternalServerError));
            }
        }
    }
}
