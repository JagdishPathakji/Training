using FrameworkDemo.Caching;
using FrameworkDemo.BusinessLogic;    
using FrameworkDemo.Helpers;
using FrameworkDemo.Models.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web.Http;
using System.Web.Http.Description;
using Swashbuckle.Swagger.Annotations;

namespace FrameworkDemo.Controllers
{
    public class CLArticleController : ApiController
    {
        /// <summary>
        /// Retrieves a list of all published articles ordered by creation date descending.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authentication:** Requires a valid JWT Bearer token in the `Authorization` header.
        /// * **Caching:** 
        ///   * Checks the server in-memory cache (`articles:published:list`) first.
        ///   * On cache miss, queries MySQL for all articles with status 'Published'.
        ///   * Results are cached for 5 minutes.
        /// * **Client Caching:** Includes `Cache-Control: private, no-cache` requiring client revalidation.
        /// * **Sorting:** Ordered newest first (`created_at DESC`).
        /// * **Empty State:** Returns an empty array `[]` with status 200 OK if no published articles exist.
        /// </remarks>
        /// <returns>A list of published articles.</returns>
        [HttpGet]
        [Route("api/articles")]
        [Authorize]
        [ResponseType(typeof(Response<List<dtoArticle>>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "List of published articles retrieved successfully.",
            typeof(Response<List<dtoArticle>>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the supplied credentials are invalid.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected server error occurred.")]
        public IHttpActionResult GetAllArticles()
        {
            try
            {
                // First, look for a usable cached list.
                List<dtoArticle> cachedArticles =
                    ApiCache.Get<List<dtoArticle>>(
                        ApiCache.PublishedArticlesListKey);

                // Our main performance improvement will come from server-side MemoryCache, which avoids repeated MySQL queries even when every request reaches the API.

                // public class ArticlesController : ApiController), you automatically have access to Request anywhere inside its methods without needing to declare it.
                // It is of type HttpRequestMessage and represents the actual incoming HTTP request made by the client. It contains all the request details, such as headers, the URL, and the HTTP verb(GET, POST, etc.).
                if (cachedArticles != null)
                {
                    return ResponseMessage(
                        HttpCacheHelper.CreatePrivateNoCacheResponse(
                            Request, Response<List<dtoArticle>>.Success(cachedArticles)));
                }

                // Cache miss: retrieve the list from MySQL through the business and database layers.
                List<dtoArticle> articles = BLArticle.GetPublishedArticles();

                // Store the successful query result for five minutes.
                ApiCache.Set(ApiCache.PublishedArticlesListKey, articles, TimeSpan.FromMinutes(5));

                return ResponseMessage(
                       HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, Response<List<dtoArticle>>.Success(articles))
                );
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected server error occurred.");
            }
        }

        /// <summary>
        /// Retrieves a single published article by its unique ID.
        /// </summary>
        /// <remarks>
        /// ### Working Details:
        /// * **Authentication: ** Requires a valid JWT Bearer token in the `Authorization` header.
        /// * **Caching: **
        ///   * Checks the in-memory server cache (`articles:published:{id}`) first.
        ///   * On cache miss, queries MySQL (`ARTICLE` and `ARTICLE_VERSION` tables) where status is `Published`.
        ///   * Successful hits are cached in server memory for 5 minutes.
        /// * **Client Caching: ** Returns `Cache-Control: private, no-cache` header requiring clients to revalidate.
        /// </remarks>
        /// <param name="id">The unique 128-bit GUID identifying the published article. (e.g., `3fa85f64-5717-4562-b3fc-2c963f66afa6`).</param>
        /// <returns>The published article matching the specified ID.</returns>
        [HttpGet]
        [Route("api/articles/{id:guid}")]
        [Authorize]
        [ResponseType(typeof(Response<dtoArticle>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Published articles retrieved successfully.",
            typeof(Response<dtoArticle>))]
        [SwaggerResponse(
            HttpStatusCode.NotFound,
            "No published article was found for the specified ID.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the supplied credentials are invalid.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected server error occured.")]
        public IHttpActionResult GetArticleById(Guid id)
        {
            try
            {
                string cacheKey = ApiCache.PublishedArticleKey(id);
                
                // Try the individual article cache first.
                dtoArticle cachedArticle = ApiCache.Get<dtoArticle>(cacheKey);

                if(cachedArticle != null)
                {
                    return ResponseMessage(
                        HttpCacheHelper.CreatePrivateNoCacheResponse(
                            Request, Response<dtoArticle>.Success(cachedArticle)));
                }


                dtoArticle article = BLArticle.GetPublishedArticle(id);
                if (article == null)
                    return Error(HttpStatusCode.NotFound, "No published article was found for the specified ID.");

                // Cache only the successfully retrieved article.
                ApiCache.Set(cacheKey, article, TimeSpan.FromMinutes(5));
                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(Request, Response<dtoArticle>.Success(article)));
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected server error occurred.");
            }
        }
       

        /// <summary>
        /// Creates a new draft article along with its initial version and content blocks.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authorization:** Requires an authenticated user with the **`Author`** role claim in their JWT.
        /// * **Author Assignment:** The author ID is automatically resolved from the token (`User.Identity.Name`).
        /// * **Validation Rules:**
        ///   * `Title` is required and limited to 255 characters.
        ///   * `Blocks` must contain at least 1 block.
        ///   * Allowed block types: `Text`, `Code`, or `Image`.
        /// * **Database Transaction:**
        ///   * Creates a new `ARTICLE` entry.
        ///   * Creates `ARTICLE_VERSION` 1 with status **'Draft'**.
        ///   * Inserts all `CONTENT_BLOCK` entries with sequential ordering.
        ///   * Fully rolled back if any insert fails.
        /// * **Cache Invalidation:** Evicts `articles:published:list` from the server cache.
        /// </remarks>
        /// <param name="request">The JSON payload containing the article title and content blocks.</param>
        /// <returns>Metadata for the newly created draft article including article ID and version ID.</returns>
        [HttpPost]
        [Route("api/articles")]
        [Authorize(Roles = "Author")]
        [ResponseType(typeof(Response<dtoCreateArticleResponse>))]
        [SwaggerResponse(
            HttpStatusCode.Created,
            "The article draft and content blocks were created successfully.",
            typeof(Response<dtoCreateArticleResponse>))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "The request payload is null, model validation failed, or an invalid block type was supplied.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the supplied JWT token is invalid/expired.")]
        [SwaggerResponse(
            HttpStatusCode.Forbidden,
            "The authenticated user does not belong to the required 'Author' role.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected error occurred during database transaction processing.")]
        public IHttpActionResult CreateArticle([FromBody] dtoCreateArticleRequest request)
        {
            if (request == null)
            {
                return Error(HttpStatusCode.BadRequest, "Request body is required.");
            }

            if (!ModelState.IsValid)
            {
                return Error(HttpStatusCode.BadRequest, "Request validation failed.");
            }

            string username = User.Identity.Name;

            if (String.IsNullOrWhiteSpace(username))
            {
                return Error(HttpStatusCode.Unauthorized, "The authenticated user could not be identified.");
            }

            try
            {
                Response<dtoCreateArticleResponse> result =
                    BLArticle.CreateNewArticle(request, username);

                if (result.IsError)
                {
                    if (result.ErrorStatusCode == HttpStatusCode.BadRequest)
                    {
                        return Error(HttpStatusCode.BadRequest, result.Message);
                    }

                    if (result.ErrorStatusCode == HttpStatusCode.Unauthorized)
                    {
                        return Error(HttpStatusCode.Unauthorized, result.Message);
                    }

                    return Error(HttpStatusCode.InternalServerError, result.Message);
                }

                ApiCache.Remove(ApiCache.PublishedArticlesListKey);
                ApiCache.Remove(
                    ApiCache.PublishedArticleKey(result.Data.ArticleId));

                return Content(HttpStatusCode.Created, Response<object>.Success(new
                {
                    articleId = result.Data.ArticleId,
                    versionId = result.Data.VersionId,
                    versionNumber = result.Data.VersionNumber,
                    status = result.Data.Status,
                    blockCount = result.Data.BlockCount
                }));
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected article creation error occurred.");
            }
        }
        /// <summary>
        /// Deletes an article and its associated versions and content blocks.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authorization:** Requires an authenticated user with the **`Author`** role claim in their JWT.
        /// * **Ownership Verification:** Only the author who created the article can delete it.
        /// * **Database Transaction:**
        ///   * Clears the current published version pointer.
        ///   * Deletes the `ARTICLE` row (cascading to versions and content blocks).
        ///   * Rolls back and returns 404 Not Found if the article does not exist or belongs to another user.
        /// * **Cache Invalidation:** Evicts both `articles:published:list` and `articles:published:{id}` from memory.
        /// </remarks>
        /// <param name="id">The unique GUID identifying the article to delete.</param>
        /// <returns>HTTP 204 No Content upon successful deletion.</returns>
        [HttpDelete]
        [Route("api/articles/{id:guid}")]
        [Authorize(Roles = "Author")]
        [SwaggerResponse(
            HttpStatusCode.NoContent,
            "The article was deleted successfully.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or supplied JWT token is invalid/expired.")]
        [SwaggerResponse(
            HttpStatusCode.Forbidden,
            "The authenticated user does not belong to the required 'Author' role.")]
        [SwaggerResponse(
            HttpStatusCode.NotFound,
            "No article with the specified ID was found belonging to the authenticated author.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected database error occurred during deletion.")]
        public IHttpActionResult DeleteArticle(Guid id)
        {
            string username = User.Identity.Name;
            if (String.IsNullOrWhiteSpace(username))
                return Error(HttpStatusCode.Unauthorized, "The authenticated user could not be identified.");
            try
            {
                if (!BLArticle.DeleteArticle(id, username))
                    return Error(HttpStatusCode.NotFound, "The article was not found for the authenticated author.");

                return Ok(Response<bool>.Success(true));
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected article deletion error occurred.");
            }
        }
        // private helper method for below HttpGet request
        private List<dtoArticle> GetPublishedArticlesByUsername(string username)
        {
            string cacheKey = ApiCache.PublishedArticlesByAuthorKey(username);
            List<dtoArticle> cachedArticles = ApiCache.Get<List<dtoArticle>>(cacheKey);
            if (cachedArticles != null)
                return cachedArticles;

            List<dtoArticle> articles = BLArticle.GetPublishedArticlesByUsername(username);
            ApiCache.Set(cacheKey, articles, TimeSpan.FromMinutes(5));
            return articles;
        }
        /// <summary>
        /// Retrieves published articles for a specific author in V1 flat format.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authentication:** Requires a valid JWT Bearer token in the `Authorization` header.
        /// * **Caching:** Cached in server memory under key `articles:published:author:{username}` for 5 minutes.
        /// * **Client Caching:** Includes `Cache-Control: private, no-cache` header.
        /// * **Format:** Returns a flat list with `ArticleId`, `Title`, and `CreatedAt`.
        /// </remarks>
        /// <param name="username">The username of the author whose articles are requested.</param>
        /// <returns>A list of published articles in V1 format.</returns>
        [HttpGet]
        [Route("api/v1/authors/{username}/articles")]
        [Authorize]
        [ResponseType(typeof(Response<List<dtoArticleAuthorV1Response>>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Author articles retrieved successfully in V1 format.",
            typeof(Response<List<dtoArticleAuthorV1Response>>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or supplied JWT token is invalid/expired.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected server error occurred.")]
        public IHttpActionResult GetPublishedArticlesV1(string username)
        {
            try
            {
                List<dtoArticle> articles =
                    GetPublishedArticlesByUsername(username);

                List<dtoArticleAuthorV1Response> response =
                    articles.Select(a => new dtoArticleAuthorV1Response
                    {
                        ArticleId = a.ArticleId,
                        Title = a.Title,
                        CreatedAt = a.CreatedAt
                    }).ToList();

                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, Response<List<dtoArticleAuthorV1Response>>.Success(response)));
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected server error occurred.");
            }
        }

        /// <summary>
        /// Retrieves published articles for a specific author in V2 nested format.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authentication:** Requires a valid JWT Bearer token in the `Authorization` header.
        /// * **Caching:** Reuses the shared author article cache for 5 minutes.
        /// * **Client Caching:** Includes `Cache-Control: private, no-cache` header.
        /// * **Format:** Returns nested JSON objects with `Id` and an inner `Article` object with `Title` and `CreatedAt`.
        /// </remarks>
        /// <param name="username">The username of the author whose articles are requested.</param>
        /// <returns>A list of published articles in V2 nested format.</returns>
        /// types of versioning
        [HttpGet]
        [Route("api/v2/authors/{username}/articles")]
        [Authorize]
        [ResponseType(typeof(Response<List<dtoArticleAuthorV2Response>>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Author articles retrieved successfully in V2 format.",
            typeof(Response<List<dtoArticleAuthorV2Response>>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or supplied JWT token is invalid/expired.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected server error occurred.")]
        public IHttpActionResult GetPublishedArticlesV2(string username)
        {
            try
            {
                List<dtoArticle> articles =
                    GetPublishedArticlesByUsername(username);

                List<dtoArticleAuthorV2Response> response =
                    articles.Select(a => new dtoArticleAuthorV2Response
                    {
                        Id = a.ArticleId,
                        Article = new dtoArticleDetailsV2
                        {
                            Title = a.Title,
                            CreatedAt = a.CreatedAt
                        }
                    }).ToList();

                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, Response<List<dtoArticleAuthorV2Response>>.Success(response)));
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected server error occurred.");
            }
        }


        /// <summary>
        /// Returns every saved version and its ordered blocks for administrative history review.
        /// </summary>
        /// <param name="articleId">ID of the article whose history is requested.</param>
        /// <returns>The article's versions from newest to oldest.</returns>
        [HttpGet]
        [Route("api/articles/{articleId:guid}/versions")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        [ResponseType(typeof(Response<List<dtoArticleVersionHistoryResponse>>))]
        [SwaggerResponse(HttpStatusCode.OK, "Article version history retrieved.", typeof(Response<List<dtoArticleVersionHistoryResponse>>))]
        [SwaggerResponse(HttpStatusCode.NotFound, "The article or its version history was not found.")]
        [SwaggerResponse(HttpStatusCode.Unauthorized, "Authentication is required or the JWT is invalid or expired.")]
        [SwaggerResponse(HttpStatusCode.Forbidden, "Only an Admin or SuperAdmin can view version history.")]
        [SwaggerResponse(HttpStatusCode.InternalServerError, "A database or server error occurred.")]
        public IHttpActionResult GetArticleVersionHistory(Guid articleId)
        {
            try
            {
                List<dtoArticleVersionHistoryResponse> versions =
                    BLArticle.GetVersionHistory(articleId);
                if (versions.Count == 0)
                    return Error(HttpStatusCode.NotFound, "The article or its version history was not found.");
                return Ok(Response<List<dtoArticleVersionHistoryResponse>>.Success(versions));
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected version-history error occurred.");
            }
        }

        /// <summary>
        /// Creates the next draft version for an article that was published or returned for improvement.
        /// </summary>
        /// <param name="articleId">ID of the existing article.</param>
        /// <param name="request">The new version title and ordered content blocks.</param>
        /// <returns>The new version ID and version number.</returns>
        [HttpPost]
        [Route("api/articles/{articleId:guid}/versions")]
        [Authorize(Roles = "Author")]
        [ResponseType(typeof(Response<dtoCreateArticleResponse>))]
        [SwaggerResponse(HttpStatusCode.Created, "A new draft version was created.", typeof(Response<dtoCreateArticleResponse>))]
        [SwaggerResponse(HttpStatusCode.BadRequest, "The request is invalid.")]
        [SwaggerResponse(HttpStatusCode.Conflict, "The article is not ready for a new version.")]
        [SwaggerResponse(HttpStatusCode.Unauthorized, "Authentication is required or the JWT is invalid or expired.")]
        [SwaggerResponse(HttpStatusCode.Forbidden, "The authenticated user does not have the Author role.")]
        [SwaggerResponse(HttpStatusCode.InternalServerError, "A database or server error occurred.")]
        public IHttpActionResult CreateArticleVersion(
            Guid articleId, [FromBody] dtoCreateArticleRequest request)
        {
            if (!ModelState.IsValid)
                return Error(HttpStatusCode.BadRequest, "Request validation failed.");
            string username = User.Identity.Name;
            if (String.IsNullOrWhiteSpace(username))
                return Error(HttpStatusCode.Unauthorized, "The authenticated user could not be identified.");
            try
            {
                FrameworkDemo.Helpers.Response<dtoCreateArticleResponse> result =
                    BLArticle.CreateNextVersion(articleId, request, username);
                if (result.IsError)
                    return Error(result.ErrorStatusCode.Value, result.Message);
                return Content(HttpStatusCode.Created, Response<dtoCreateArticleResponse>.Success(result.Data));
            }
            catch (KeyNotFoundException)
            {
                return Error(HttpStatusCode.NotFound, "The article was not found.");
            }
            catch (InvalidOperationException exception)
            {
                return Error(HttpStatusCode.Conflict, exception.Message);
            }
            catch (Exception)
            {
                return Error(HttpStatusCode.InternalServerError, "An unexpected article-version error occurred.");
            }
        }

        /// <summary>
        /// Submits the author's draft article for editor review.
        /// </summary>
        /// <param name="articleId">ID of the article to submit.</param>
        /// <param name="versionId">Optional exact version ID. Use this ID from the pending review or version response.</param>
        /// <returns>The article ID and its new status.</returns>
        [HttpPost]
        [Route("api/articles/{articleId:guid}/submit-for-review")]
        [Route("api/articles/{articleId:guid}/versions/{versionId:guid}/submit-for-review")]
        [Authorize(Roles = "Author")]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "The draft was submitted for editor review.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the JWT is invalid or expired.")]
        [SwaggerResponse(
            HttpStatusCode.Forbidden,
            "The authenticated user does not have the Author role.")]
        [SwaggerResponse(
            HttpStatusCode.Conflict,
            "The article does not belong to the caller or is no longer a Draft.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "A database or server error occurred.")]
        public IHttpActionResult SubmitForReview(Guid articleId, Guid? versionId = null)
        {
            string username = User.Identity.Name;
            if (String.IsNullOrWhiteSpace(username))
                return Error(HttpStatusCode.Unauthorized, "The authenticated user could not be identified.");
            try
            {
                if (!BLArticle.SubmitForReview(articleId, versionId, username))
                    return Error(HttpStatusCode.Conflict, "The article may not belong to you or may no longer be a Draft.");
                return Ok(Response<object>.Success(new { articleId = articleId, versionId = versionId, status = "Pending Editor Review" }));
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return Error(HttpStatusCode.InternalServerError, "An unexpected review-submission error occurred.");
            }
        }
        /// <summary>
        /// Lists articles waiting for editor review.
        /// </summary>
        /// <returns>Pending articles with their author and version details.</returns>
        [HttpGet]
        [Route("api/articles/pending-review")]
        [Authorize(Roles = "Editor")]
        [ResponseType(typeof(Response<List<dtoPendingReviewArticleResponse>>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Pending review articles retrieved.",
            typeof(Response<List<dtoPendingReviewArticleResponse>>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the JWT is invalid or expired.")]
        [SwaggerResponse(
            HttpStatusCode.Forbidden,
            "The authenticated user does not have the Editor role.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "A database or server error occurred.")]
        public IHttpActionResult GetPendingReviewArticles()
        {
            try
            {
                return Ok(Response<List<dtoPendingReviewArticleResponse>>.Success(BLArticle.GetPendingReviewArticles()));
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return Error(HttpStatusCode.InternalServerError, "An unexpected pending-review error occurred.");
            }
        }
        /// <summary>
        /// Gets the details and content of an article awaiting review.
        /// </summary>
        /// <param name="articleId">ID of the article to review.</param>
        /// <returns>The pending article and its ordered content blocks.</returns>
        [HttpGet]
        [Route("api/articles/{articleId:guid}/review-details")]
        [Route("api/articles/{articleId:guid}/versions/{versionId:guid}/review-details")]
        [Authorize(Roles = "Editor")]
        [ResponseType(typeof(Response<dtoArticleReviewDetailsResponse>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Pending article details retrieved.",
            typeof(Response<dtoArticleReviewDetailsResponse>))]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Authentication is required or the JWT is invalid or expired.")]
        [SwaggerResponse(
            HttpStatusCode.Forbidden,
            "The authenticated user does not have the Editor role.")]
        [SwaggerResponse(
            HttpStatusCode.NotFound,
            "The article is not waiting for review.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "A database or server error occurred.")]
        public IHttpActionResult GetPendingReviewArticleDetails(
            Guid articleId, Guid? versionId = null)
        {
            try
            {
                dtoArticleReviewDetailsResponse response =
                    BLArticle.GetPendingReviewDetails(articleId, versionId);
                return response == null
                    ? Error(HttpStatusCode.NotFound, "The article is not waiting for review.")
                    : Ok(Response<dtoArticleReviewDetailsResponse>.Success(response));
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return Error(HttpStatusCode.InternalServerError, "An unexpected review-details error occurred.");
            }
        }
        /// <summary>
        /// Records an Editor's decision on an article awaiting review.
        /// </summary>
        /// <param name="articleId">ID of the article being reviewed.</param>
        /// <param name="request">The decision and required feedback.</param>
        [HttpPost]
        [Route("api/articles/{articleId:guid}/review-decision")]
        [Route("api/articles/{articleId:guid}/versions/{versionId:guid}/review-decision")]
        [Authorize(Roles = "Editor")]
        [SwaggerResponse(HttpStatusCode.OK, "The Editor's decision was saved.")]
        [SwaggerResponse(HttpStatusCode.BadRequest, "The request or decision is invalid.")]
        [SwaggerResponse(HttpStatusCode.Forbidden, "The Editor cannot review their own article.")]
        [SwaggerResponse(HttpStatusCode.NotFound, "The article is not waiting for review.")]
        [SwaggerResponse(HttpStatusCode.InternalServerError, "A database or server error occurred.")]
        public IHttpActionResult DecideArticleReview(
            Guid articleId,
            [FromBody] dtoArticleReviewDecisionRequest request,
            Guid? versionId = null)
        {
            if (!ModelState.IsValid)
                return Error(HttpStatusCode.BadRequest, "Request validation failed.");
            try
            {
                FrameworkDemo.Helpers.Response<dtoArticleReviewDecisionResponse> result =
                    BLArticle.DecideReview(articleId, versionId, request, User.Identity.Name);
                if (result.IsError)
                    return Error(result.ErrorStatusCode.Value, result.Message);
                return Ok(Response<dtoArticleReviewDecisionResponse>.Success(result.Data));
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return Error(HttpStatusCode.InternalServerError, "An unexpected review-decision error occurred.");
            }
        }

        private IHttpActionResult Error(HttpStatusCode statusCode, string message)
        {
            return Content(statusCode, Response<object>.Error(message, statusCode));
        }
    }
};
