using FrameworkDemo.Caching;    
using FrameworkDemo.Database;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web.Http;
using System.Web.Http.Description;
using Swashbuckle.Swagger.Annotations;

namespace FrameworkDemo.Controllers
{
    public class ArticlesController : ApiController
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
        [ResponseType(typeof(IEnumerable<Article>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "List of published articles retrieved successfully.",
            typeof(IEnumerable<Article>))]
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
                List<Article> cachedArticles =
                    ApiCache.Get<List<Article>>(
                        ApiCache.PublishedArticlesListKey);

                // Our main performance improvement will come from server-side MemoryCache, which avoids repeated MySQL queries even when every request reaches the API.

                // public class ArticlesController : ApiController), you automatically have access to Request anywhere inside its methods without needing to declare it.
                // It is of type HttpRequestMessage and represents the actual incoming HTTP request made by the client. It contains all the request details, such as headers, the URL, and the HTTP verb(GET, POST, etc.).
                if (cachedArticles != null)
                {
                    return ResponseMessage(
                        HttpCacheHelper.CreatePrivateNoCacheResponse(
                            Request, cachedArticles));
                }

                // Cache miss: retrieve the list from MySQL.
                List<Article> articles = new List<Article>();

                string query = @"
                SELECT
                        BIN_TO_UUID(a.article_id, 1) AS article_id,
                        BIN_TO_UUID(a.author_id, 1) AS author_id,
                        av.title,
                        a.created_at
                    FROM ARTICLE a
                    INNER JOIN ARTICLE_VERSION av
                        ON av.version_id = a.current_published_version_id
                    INNER JOIN STATUS s
                        ON s.status_id = av.status_id
                    WHERE s.status_name = @PublishedStatus
                    ORDER BY a.created_at DESC;
                ";

                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@PublishedStatus", "Published");
                    
                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            while(reader.Read())
                            {
                                Article article = new Article
                                {
                                    ArticleId = Guid.Parse(
                                        reader.GetString(
                                            reader.GetOrdinal("article_id"))),
                                    AuthorId = Guid.Parse(
                                        reader.GetString(
                                            reader.GetOrdinal("author_id"))),
                                    Title = reader.GetString(
                                        reader.GetOrdinal("title")),

                                    CreatedAt = reader.GetDateTime(
                                        reader.GetOrdinal("created_at"))
                                };

                                articles.Add(article);
                            }
                        }
                    } 
                }

                // Store the successful query result for five minutes.
                ApiCache.Set(ApiCache.PublishedArticlesListKey, articles, TimeSpan.FromMinutes(5));

                return ResponseMessage(
                       HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, articles)
                );
            }
            catch (Exception)
            {
                return InternalServerError();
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
        [ResponseType(typeof(Article))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Published articles retrieved successfully.",
            typeof(Article))]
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
                Article cachedArticle = ApiCache.Get<Article>(cacheKey);

                if(cachedArticle != null)
                {
                    return ResponseMessage(
                        HttpCacheHelper.CreatePrivateNoCacheResponse(
                            Request, cachedArticle));
                }


                // Cache miss: query MySQL.
                string query = @"
                    SELECT
                        BIN_TO_UUID(a.article_id, 1) AS article_id,
                        BIN_TO_UUID(a.author_id, 1) AS author_id,
                        av.title,
                        a.created_at
                    FROM ARTICLE a
                    INNER JOIN ARTICLE_VERSION av
                        ON av.version_id = a.current_published_version_id
                    INNER JOIN STATUS s
                        ON s.status_id = av.status_id
                    WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                      AND s.status_name = @PublishedStatus
                    LIMIT 1;";

                 using (MySqlConnection connection =
                           DatabaseConnection.Create())
                    {
                        connection.Open();

                        using (MySqlCommand command =
                               new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue(
                                "@ArticleId", id.ToString());

                            command.Parameters.AddWithValue(
                                "@PublishedStatus", "Published");

                            using (MySqlDataReader reader =
                                   command.ExecuteReader())
                            {
                                if (!reader.Read())
                                {
                                    return NotFound();
                                }

                                Article article = new Article
                                {
                                    ArticleId = Guid.Parse(
                                        reader.GetString(
                                            reader.GetOrdinal("article_id"))),

                                    AuthorId = Guid.Parse(
                                        reader.GetString(
                                            reader.GetOrdinal("author_id"))),

                                    Title = reader.GetString(
                                        reader.GetOrdinal("title")),

                                    CreatedAt = reader.GetDateTime(
                                        reader.GetOrdinal("created_at"))
                                };

                            // Cache only the successfully retrieved article.
                            ApiCache.Set(
                                cacheKey,
                                article,
                                TimeSpan.FromMinutes(5));

                            return ResponseMessage(
                                   HttpCacheHelper.CreatePrivateNoCacheResponse(
                                    Request, article)
                             );
                        }
                    }
                 }
            }
            catch (Exception)
            {
                return InternalServerError();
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
        [ResponseType(typeof(CreateArticleResponse))]
        [SwaggerResponse(
            HttpStatusCode.Created,
            "The article draft and content blocks were created successfully.",
            typeof(CreateArticleResponse))]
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
        public IHttpActionResult CreateArticle([FromBody] CreateArticleRequest request)
        {
            try
            {
                if(request == null)
                {
                    return BadRequest("Request body is required");
                }

                if(!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                if(String.IsNullOrWhiteSpace(request.Title))
                {
                    return BadRequest("Title is required");
                }

                if(request.Blocks == null || request.Blocks.Count == 0)
                {
                    return BadRequest("At least one block is required");
                }

                List<string> blockTypes = new List<string>();
                foreach(CreateArticleBlockRequest block in request.Blocks)
                {
                    if(block == null || String.IsNullOrWhiteSpace(block.Type) || String.IsNullOrWhiteSpace(block.Content))
                    {
                        return BadRequest("Each block must have a type and content");
                    }

                    string blockType;
                    switch(block.Type.Trim().ToLower())
                    {
                        case "text":
                            blockType = "Text";
                            break;
                        case "code":
                            blockType = "Code";
                            break;
                        case "image":
                            blockType = "Image";
                            break;
                        default:
                            return BadRequest($"Invalid block type: {block.Type}");
                    }

                    blockTypes.Add(blockType);
                }

                // The JWT created by server contains the username claim.
                // The author ID is looked up from that authenticated username,
                // rather than accepted from the request body.
                string username = User.Identity.Name;
                if (String.IsNullOrWhiteSpace(username))
                {
                    return Unauthorized();
                }

                Guid articleId = Guid.NewGuid();
                Guid versionId = Guid.NewGuid();

                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlTransaction transaction =
                        connection.BeginTransaction())
                    {
                        string insertArticleQuery = @"
                    INSERT INTO ARTICLE (article_id, author_id)
                    SELECT
                        UUID_TO_BIN(@ArticleId, 1),
                        u.user_id
                    FROM `USER` u
                    WHERE u.username = @Username;";

                        using (MySqlCommand command =
                            new MySqlCommand(
                                insertArticleQuery,
                                connection,
                                transaction))
                        {
                            command.Parameters.Add(
                                "@ArticleId",
                                MySqlDbType.VarChar,
                                36).Value = articleId.ToString();

                            command.Parameters.Add(
                                "@Username",
                                MySqlDbType.VarChar,
                                100).Value = username;

                            if (command.ExecuteNonQuery() != 1)
                            {
                                transaction.Rollback();
                                return Unauthorized();
                            }
                        }

                        string insertVersionQuery = @"
                    INSERT INTO ARTICLE_VERSION
                        (version_id, article_id, version_number,
                         title, status_id, created_by)
                    SELECT
                        UUID_TO_BIN(@VersionId, 1),
                        a.article_id,
                        1,
                        @Title,
                        s.status_id,
                        a.author_id
                    FROM ARTICLE a
                    INNER JOIN STATUS s
                        ON s.status_name = @DraftStatus
                    WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1);";

                        using (MySqlCommand command =
                            new MySqlCommand(
                                insertVersionQuery,
                                connection,
                                transaction))
                        {
                            command.Parameters.Add(
                                "@VersionId",
                                MySqlDbType.VarChar,
                                36).Value = versionId.ToString();

                            command.Parameters.Add(
                                "@ArticleId",
                                MySqlDbType.VarChar,
                                36).Value = articleId.ToString();

                            command.Parameters.Add(
                                "@Title",
                                MySqlDbType.VarChar,
                                255).Value = request.Title;

                            command.Parameters.Add(
                                "@DraftStatus",
                                MySqlDbType.VarChar,
                                50).Value = "Draft";

                            if (command.ExecuteNonQuery() != 1)
                            {
                                transaction.Rollback();
                                return InternalServerError();
                            }
                        }

                        string insertBlockQuery = @"
                    INSERT INTO CONTENT_BLOCK
                        (version_id, block_type_id, content_data,
                         sequence_order)
                    SELECT
                        UUID_TO_BIN(@VersionId, 1),
                        bt.block_type_id,
                        @Content,
                        @SequenceOrder
                    FROM BLOCK_TYPE bt
                    WHERE bt.type_name = @BlockType;";

                        for (int i = 0; i < request.Blocks.Count; i++)
                        {
                            using (MySqlCommand command =
                                new MySqlCommand(
                                    insertBlockQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@VersionId",
                                    MySqlDbType.VarChar,
                                    36).Value = versionId.ToString();

                                command.Parameters.Add(
                                    "@Content",
                                    MySqlDbType.Text).Value =
                                        request.Blocks[i].Content;

                                command.Parameters.Add(
                                    "@SequenceOrder",
                                    MySqlDbType.Int32).Value = i + 1;

                                command.Parameters.Add(
                                    "@BlockType",
                                    MySqlDbType.VarChar,
                                    50).Value = blockTypes[i];

                                if (command.ExecuteNonQuery() != 1)
                                {
                                    transaction.Rollback();
                                    return InternalServerError();
                                }
                            }
                        }

                        transaction.Commit();
                    }
                }

                ApiCache.Remove(ApiCache.PublishedArticlesListKey);
                ApiCache.Remove(ApiCache.PublishedArticleKey(articleId));

                return Content(HttpStatusCode.Created, new
                {
                    articleId = articleId,
                    versionId = versionId,
                    versionNumber = 1,
                    status = "Draft",
                    blockCount = request.Blocks.Count
                });
            }
            catch (Exception)
            {
                return InternalServerError();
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
            try
            {
                // User is a property provided by Web API for the current request's authenticated user.
                // The JWT middleware sets that user after validating the request's bearer action.
                // dentity represents the user’s identity, and Name is its username. Your JwtTokenHelper
                // puts the username into the token as a name claim. So User.Identity.Name reads the username from the validated identity—not from the request body.
                string username = User.Identity.Name;

                if (String.IsNullOrWhiteSpace(username))
                {
                    return Unauthorized();
                }

                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlTransaction transaction =
                        connection.BeginTransaction())
                    {
                        // Clear the published-version reference before deleting.
                        string clearPublishedVersionQuery = @"
                            UPDATE ARTICLE a
                            INNER JOIN `USER` u
                                ON u.user_id = a.author_id
                            SET a.current_published_version_id = NULL
                            WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                              AND u.username = @Username;";

                        using (MySqlCommand command =
                            new MySqlCommand(
                                clearPublishedVersionQuery,
                                connection,
                                transaction))
                        {
                            command.Parameters.Add(
                                "@ArticleId",
                                MySqlDbType.VarChar,
                                36).Value = id.ToString();

                            command.Parameters.Add(
                                "@Username",
                                MySqlDbType.VarChar,
                                100).Value = username;

                            command.ExecuteNonQuery();
                        }

                        string deleteArticleQuery = @"
                            DELETE a
                            FROM ARTICLE a
                            INNER JOIN `USER` u
                                ON u.user_id = a.author_id
                            WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                              AND u.username = @Username;";

                        using (MySqlCommand command =
                            new MySqlCommand(
                                deleteArticleQuery,
                                connection,
                                transaction))
                        {
                            command.Parameters.Add(
                                "@ArticleId",
                                MySqlDbType.VarChar,
                                36).Value = id.ToString();

                            command.Parameters.Add(
                                "@Username",
                                MySqlDbType.VarChar,
                                100).Value = username;

                            if (command.ExecuteNonQuery() != 1)
                            {
                                transaction.Rollback();
                                return NotFound();
                            }
                        }

                        transaction.Commit();
                    }
                }

                // Invalidate cached data only after deletion succeeds.
                ApiCache.Remove(ApiCache.PublishedArticlesListKey);
                ApiCache.Remove(ApiCache.PublishedArticleKey(id));

                return StatusCode(HttpStatusCode.NoContent);
            }
            catch (Exception)
            {
                return InternalServerError();
            }
        }

        // private helper method for below HttpGet request
        private List<Article> GetPublishedArticlesByUsername(string username)
        {
            string cacheKey =
                ApiCache.PublishedArticlesByAuthorKey(username);

            // 1. Check server-side cache first.
            List<Article> cachedArticles =
                ApiCache.Get<List<Article>>(cacheKey);

            if (cachedArticles != null)
            {
                return cachedArticles;
            }

            // 2. Cache miss: query MySQL.
            List<Article> articles = new List<Article>();

            string query = @"
                SELECT
                    BIN_TO_UUID(a.article_id, 1) AS article_id,
                    BIN_TO_UUID(a.author_id, 1) AS author_id,
                    av.title,
                    a.created_at
                FROM USER u
                INNER JOIN ARTICLE a
                    ON a.author_id = u.user_id
                INNER JOIN ARTICLE_VERSION av
                    ON av.version_id = a.current_published_version_id
                INNER JOIN STATUS s
                    ON s.status_id = av.status_id
                WHERE u.username = @Username
                  AND s.status_name = @PublishedStatus
                ORDER BY a.created_at DESC;";

            using (MySqlConnection connection =
                   DatabaseConnection.Create())
            {
                connection.Open();

                using (MySqlCommand command =
                       new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue(
                        "@Username", username);

                    command.Parameters.AddWithValue(
                        "@PublishedStatus", "Published");

                    using (MySqlDataReader reader =
                           command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Article article = new Article
                            {
                                ArticleId = Guid.Parse(
                                    reader.GetString(
                                        reader.GetOrdinal("article_id"))),

                                AuthorId = Guid.Parse(
                                    reader.GetString(
                                        reader.GetOrdinal("author_id"))),

                                Title = reader.GetString(
                                    reader.GetOrdinal("title")),

                                CreatedAt = reader.GetDateTime(
                                    reader.GetOrdinal("created_at"))
                            };

                            articles.Add(article);
                        }
                    }
                }
            }

            // 3. Cache the complete result, including an empty list.
            ApiCache.Set(
                cacheKey,
                articles,
                TimeSpan.FromMinutes(5));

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
        [ResponseType(typeof(IEnumerable<ArticleAuthorV1Response>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Author articles retrieved successfully in V1 format.",
            typeof(IEnumerable<ArticleAuthorV1Response>))]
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
                List<Article> articles =
                    GetPublishedArticlesByUsername(username);

                List<ArticleAuthorV1Response> response =
                    articles.Select(a => new ArticleAuthorV1Response
                    {
                        ArticleId = a.ArticleId,
                        Title = a.Title,
                        CreatedAt = a.CreatedAt
                    }).ToList();

                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, response));
            }
            catch (Exception)
            {
                return InternalServerError();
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
        [ResponseType(typeof(IEnumerable<ArticleAuthorV2Response>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Author articles retrieved successfully in V2 format.",
            typeof(IEnumerable<ArticleAuthorV2Response>))]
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
                List<Article> articles =
                    GetPublishedArticlesByUsername(username);

                List<ArticleAuthorV2Response> response =
                    articles.Select(a => new ArticleAuthorV2Response
                    {
                        Id = a.ArticleId,
                        Article = new ArticleDetailsV2
                        {
                            Title = a.Title,
                            CreatedAt = a.CreatedAt
                        }
                    }).ToList();

                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, response));
            }
            catch (Exception)
            {
                return InternalServerError();
            }
        }


        /// <summary>
        /// Submits the author's draft article for editor review.
        /// </summary>
        /// <param name="articleId">ID of the article to submit.</param>
        /// <returns>The article ID and its new status.</returns>
        [HttpPost]
        [Route("api/articles/{articleId:guid}/submit-for-review")]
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
        public IHttpActionResult SubmitForReview(Guid articleId)
        {
            string username = User.Identity.Name;

            if (String.IsNullOrWhiteSpace(username))
            {
                return Unauthorized();
            }

            string query = @"
                UPDATE ARTICLE_VERSION av
                INNER JOIN `USER` u
                    ON u.user_id = av.created_by
                SET av.status_id = (
                    SELECT status_id
                    FROM STATUS
                    WHERE status_name = @ReviewStatus
                )
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND u.username = @Username
                  AND av.status_id = (
                      SELECT status_id
                      FROM STATUS
                      WHERE status_name = @DraftStatus
                  );";

            try
            {
                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command =
                        new MySqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@ArticleId",
                            MySqlDbType.VarChar,
                            36).Value = articleId.ToString();

                        command.Parameters.Add(
                            "@Username",
                            MySqlDbType.VarChar,
                            100).Value = username;

                        command.Parameters.Add(
                            "@ReviewStatus",
                            MySqlDbType.VarChar,
                            50).Value = "Pending Editor Review";

                        command.Parameters.Add(
                            "@DraftStatus",
                            MySqlDbType.VarChar,
                            50).Value = "Draft";

                        int rowsUpdated = command.ExecuteNonQuery();

                        if (rowsUpdated != 1)
                        {
                            return Content(
                                HttpStatusCode.Conflict,
                                new
                                {
                                    message = "The article may not belong to you or may no longer be a Draft."
                                });
                        }
                    }
                }

                return Ok(new
                {
                    articleId = articleId,
                    status = "Pending Editor Review"
                });
            }
            catch (MySqlException exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
        }

        /// <summary>
        /// Lists articles waiting for editor review.
        /// </summary>
        /// <returns>Pending articles with their author and version details.</returns>
        [HttpGet]
        [Route("api/articles/pending-review")]
        [Authorize(Roles = "Editor")]
        [ResponseType(typeof(List<PendingReviewArticleResponse>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Pending review articles retrieved.",
            typeof(List<PendingReviewArticleResponse>))]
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
            string query = @"
                SELECT
                    BIN_TO_UUID(av.article_id, 1) AS ArticleId,
                    BIN_TO_UUID(av.version_id, 1) AS VersionId,
                    av.title AS Title,
                    u.username AS AuthorUsername,
                    av.created_at AS VersionCreatedAt
                FROM ARTICLE_VERSION av
                INNER JOIN `USER` u
                    ON u.user_id = av.created_by
                WHERE av.status_id = (
                    SELECT status_id
                    FROM STATUS
                    WHERE status_name = @PendingStatus
                )
                ORDER BY av.created_at ASC;";

            List<PendingReviewArticleResponse> articles =
                new List<PendingReviewArticleResponse>();

            try
            {
                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@PendingStatus",
                            MySqlDbType.VarChar,
                            50).Value = "Pending Editor Review";

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                articles.Add(new PendingReviewArticleResponse
                                {
                                    ArticleId = Guid.Parse(
                                        reader.GetString("ArticleId")),

                                    VersionId = Guid.Parse(
                                        reader.GetString("VersionId")),

                                    Title = reader.GetString("Title"),

                                    AuthorUsername =
                                        reader.GetString("AuthorUsername"),

                                    VersionCreatedAt =
                                        reader.GetDateTime("VersionCreatedAt")
                                });
                            }
                        }
                    }
                }

                return Ok(articles);
            }
            catch (MySqlException exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
        }

        /// <summary>
        /// Gets the details and content of an article awaiting review.
        /// </summary>
        /// <param name="articleId">ID of the article to review.</param>
        /// <returns>The pending article and its ordered content blocks.</returns>
        [HttpGet]
        [Route("api/articles/{articleId:guid}/review-details")]
        [Authorize(Roles = "Editor")]
        [ResponseType(typeof(ArticleReviewDetailsResponse))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Pending article details retrieved.",
            typeof(ArticleReviewDetailsResponse))]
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
        public IHttpActionResult GetPendingReviewArticleDetails(Guid articleId)
        {
            string articleQuery = @"
                SELECT
                    BIN_TO_UUID(av.version_id, 1) AS VersionId,
                    av.title AS Title,
                    u.username AS AuthorUsername,
                    av.created_at AS VersionCreatedAt
                FROM ARTICLE_VERSION av
                INNER JOIN `USER` u
                    ON u.user_id = av.created_by
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND av.status_id = (
                      SELECT status_id
                      FROM STATUS
                      WHERE status_name = @PendingStatus
                  )
                LIMIT 1;";

            string blocksQuery = @"
                SELECT
                    bt.type_name AS BlockType,
                    cb.content_data AS Content,
                    cb.sequence_order AS SequenceOrder
                FROM CONTENT_BLOCK cb
                INNER JOIN BLOCK_TYPE bt
                    ON bt.block_type_id = cb.block_type_id
                WHERE cb.version_id = UUID_TO_BIN(@VersionId, 1)
                ORDER BY cb.sequence_order;";

            try
            {
                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    ArticleReviewDetailsResponse response = null;

                    using (MySqlCommand command =
                        new MySqlCommand(articleQuery, connection))
                    {
                        command.Parameters.Add(
                            "@ArticleId",
                            MySqlDbType.VarChar,
                            36).Value = articleId.ToString();

                        command.Parameters.Add(
                            "@PendingStatus",
                            MySqlDbType.VarChar,
                            50).Value = "Pending Editor Review";

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                response = new ArticleReviewDetailsResponse
                                {
                                    ArticleId = articleId,
                                    VersionId = Guid.Parse(
                                        reader.GetString("VersionId")),
                                    Title = reader.GetString("Title"),
                                    AuthorUsername =
                                        reader.GetString("AuthorUsername"),
                                    VersionCreatedAt =
                                        reader.GetDateTime("VersionCreatedAt")
                                };
                            }
                        }
                    }

                    if (response == null)
                    {
                        return NotFound();
                    }

                    using (MySqlCommand command =
                        new MySqlCommand(blocksQuery, connection))
                    {
                        command.Parameters.Add(
                            "@VersionId",
                            MySqlDbType.VarChar,
                            36).Value = response.VersionId.ToString();

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int contentOrdinal =
                                    reader.GetOrdinal("Content");

                                response.Blocks.Add(
                                    new ArticleReviewContentBlockResponse
                                    {
                                        Type = reader.GetString("BlockType"),
                                        Content = reader.IsDBNull(contentOrdinal)
                                            ? null
                                            : reader.GetString(contentOrdinal),
                                        SequenceOrder =
                                            reader.GetInt32("SequenceOrder")
                                    });
                            }
                        }
                    }

                    return Ok(response);
                }
            }
            catch (MySqlException exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
        }


        /// <summary>
        /// Records an Editor's decision on an article awaiting review.
        /// </summary>
        /// <param name="articleId">ID of the article being reviewed.</param>
        /// <param name="request">The decision and required feedback.</param>
        [HttpPost]
        [Route("api/articles/{articleId:guid}/review-decision")]
        [Authorize(Roles = "Editor")]
        [SwaggerResponse(HttpStatusCode.OK, "The Editor's decision was saved.")]
        [SwaggerResponse(HttpStatusCode.BadRequest, "The request or decision is invalid.")]
        [SwaggerResponse(HttpStatusCode.Forbidden, "The Editor cannot review their own article.")]
        [SwaggerResponse(HttpStatusCode.NotFound, "The article is not waiting for review.")]
        [SwaggerResponse(HttpStatusCode.InternalServerError, "A database or server error occurred.")]
        public IHttpActionResult DecideArticleReview(
            Guid articleId,
            [FromBody] ArticleReviewDecisionRequest request)
        {
            if (request == null)
            {
                return BadRequest("Request body is required.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            string decision = request.Decision.Trim();

            if (String.Equals(decision, "Published",
                StringComparison.OrdinalIgnoreCase))
            {
                decision = "Published";
            }
            else if (String.Equals(decision, "Rejected",
                StringComparison.OrdinalIgnoreCase))
            {
                decision = "Rejected";
            }
            else if (String.Equals(decision, "Needs Improvement",
                StringComparison.OrdinalIgnoreCase))
            {
                decision = "Needs Improvement";
            }
            else
            {
                return BadRequest(
                    "Decision must be Published, Rejected, or Needs Improvement.");
            }

            string feedback = request.Feedback.Trim();

            if (String.IsNullOrWhiteSpace(feedback))
            {
                return BadRequest("Review feedback is required.");
            }

            string editorUsername = User.Identity.Name;

            if (String.IsNullOrWhiteSpace(editorUsername))
            {
                return Unauthorized();
            }

            string editorIdQuery = @"
                SELECT BIN_TO_UUID(user_id, 1)
                FROM `USER`
                WHERE username = @Username
                LIMIT 1;";

            string pendingVersionQuery = @"
                SELECT
                    BIN_TO_UUID(version_id, 1) AS VersionId,
                    BIN_TO_UUID(created_by, 1) AS AuthorId,
                    (SELECT username
                     FROM `USER`
                     WHERE user_id = ARTICLE_VERSION.created_by) AS AuthorUsername
                FROM ARTICLE_VERSION
                WHERE article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND status_id = (
                      SELECT status_id
                      FROM STATUS
                      WHERE status_name = @PendingStatus
                  )
                FOR UPDATE;";

            try
            {
                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlTransaction transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            Guid editorId;

                            using (MySqlCommand command = new MySqlCommand(
                                editorIdQuery, connection, transaction))
                            {
                                command.Parameters.Add(
                                    "@Username",
                                    MySqlDbType.VarChar,
                                    100).Value = editorUsername;

                                object result = command.ExecuteScalar();

                                if (result == null || result == DBNull.Value)
                                {
                                    transaction.Rollback();
                                    return Unauthorized();
                                }

                                editorId = Guid.Parse(Convert.ToString(result));
                            }

                            Guid versionId;
                            Guid authorId;
                            string authorUsername;

                            using (MySqlCommand command = new MySqlCommand(
                                pendingVersionQuery, connection, transaction))
                            {
                                command.Parameters.Add(
                                    "@ArticleId",
                                    MySqlDbType.VarChar,
                                    36).Value = articleId.ToString();

                                command.Parameters.Add(
                                    "@PendingStatus",
                                    MySqlDbType.VarChar,
                                    50).Value = "Pending Editor Review";

                                using (MySqlDataReader reader = command.ExecuteReader())
                                {
                                    if (!reader.Read())
                                    {
                                        transaction.Rollback();
                                        return NotFound();
                                    }

                                    versionId = Guid.Parse(reader.GetString("VersionId"));
                                    authorId = Guid.Parse(reader.GetString("AuthorId"));
                                    authorUsername = reader.GetString("AuthorUsername");
                                }
                            }

                            if (editorId == authorId)
                            {
                                transaction.Rollback();
                                return StatusCode(HttpStatusCode.Forbidden);
                            }

                            string insertReviewQuery = @"
                                INSERT INTO EDITORIAL_REVIEW
                                    (version_id, editor_id, decision, feedback)
                                VALUES
                                    (
                                        UUID_TO_BIN(@VersionId, 1),
                                        UUID_TO_BIN(@EditorId, 1),
                                        @Decision,
                                        @Feedback
                                    );";

                            using (MySqlCommand command = new MySqlCommand(
                                insertReviewQuery, connection, transaction))
                            {
                                command.Parameters.Add(
                                    "@VersionId",
                                    MySqlDbType.VarChar,
                                    36).Value = versionId.ToString();

                                command.Parameters.Add(
                                    "@EditorId",
                                    MySqlDbType.VarChar,
                                    36).Value = editorId.ToString();

                                command.Parameters.Add(
                                    "@Decision",
                                    MySqlDbType.VarChar,
                                    50).Value = decision;

                                command.Parameters.Add(
                                    "@Feedback",
                                    MySqlDbType.Text).Value = feedback;

                                command.ExecuteNonQuery();
                            }

                            string updateStatusQuery = @"
                                UPDATE ARTICLE_VERSION
                                SET status_id = (
                                    SELECT status_id
                                    FROM STATUS
                                    WHERE status_name = @Decision
                                )
                                WHERE version_id = UUID_TO_BIN(@VersionId, 1)
                                  AND status_id = (
                                      SELECT status_id
                                      FROM STATUS
                                      WHERE status_name = @PendingStatus
                                  );";

                            using (MySqlCommand command = new MySqlCommand(
                                updateStatusQuery, connection, transaction))
                            {
                                command.Parameters.Add(
                                    "@Decision",
                                    MySqlDbType.VarChar,
                                    50).Value = decision;

                                command.Parameters.Add(
                                    "@VersionId",
                                    MySqlDbType.VarChar,
                                    36).Value = versionId.ToString();

                                command.Parameters.Add(
                                    "@PendingStatus",
                                    MySqlDbType.VarChar,
                                    50).Value = "Pending Editor Review";

                                if (command.ExecuteNonQuery() != 1)
                                {
                                    throw new InvalidOperationException(
                                        "The pending article status was not updated.");
                                }
                            }

                            if (decision == "Published")
                            {
                                string publishQuery = @"
                                UPDATE ARTICLE
                                SET current_published_version_id =
                                    UUID_TO_BIN(@VersionId, 1)
                                WHERE article_id = UUID_TO_BIN(@ArticleId, 1);";

                                using (MySqlCommand command = new MySqlCommand(
                                    publishQuery, connection, transaction))
                                {
                                    command.Parameters.Add(
                                        "@VersionId",
                                        MySqlDbType.VarChar,
                                        36).Value = versionId.ToString();

                                    command.Parameters.Add(
                                        "@ArticleId",
                                        MySqlDbType.VarChar,
                                        36).Value = articleId.ToString();

                                    if (command.ExecuteNonQuery() != 1)
                                    {
                                        throw new InvalidOperationException(
                                            "The article's published version was not set.");
                                    }
                                }
                            }

                            transaction.Commit();

                            if (decision == "Published")
                            {
                                ApiCache.Remove(ApiCache.PublishedArticlesListKey);
                                ApiCache.Remove(ApiCache.PublishedArticleKey(articleId));
                                ApiCache.Remove(
                                    ApiCache.PublishedArticlesByAuthorKey(authorUsername));
                            }
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                return Ok(new
                {
                    articleId = articleId,
                    decision = decision,
                    feedback = feedback
                });
            }
            catch (MySqlException exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return InternalServerError();
            }
        }
    }
};
