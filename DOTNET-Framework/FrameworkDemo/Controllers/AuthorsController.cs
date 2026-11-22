using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Http;
using System.Web.Http.Description;
using Swashbuckle.Swagger.Annotations;
using FrameworkDemo.Models;
using FrameworkDemo.Database;
using MySql.Data.MySqlClient;
using FrameworkDemo.Caching;
using FrameworkDemo.Helpers;

namespace FrameworkDemo.Controllers
{
    public class AuthorsController : ApiController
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
        [Authorize]
        [ResponseType(typeof(IEnumerable<Author>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "List of authors retrieved successfully.",
            typeof(IEnumerable<Author>))]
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
                List<Author> cachedAuthors =
                    ApiCache.Get<List<Author>>(ApiCache.AuthorsListKey);

                if(cachedAuthors != null)
                {
                    return ResponseMessage(
                        HttpCacheHelper.CreatePrivateNoCacheResponse(
                            Request, cachedAuthors));
                }

                // Cache miss: retrieve authors from MySQL.
                List<Author> authors = new List<Author>();

                string query = @"
                    SELECT
                        BIN_TO_UUID(u.user_id, 1) AS user_id,
                        u.username,
                        u.email,
                        u.created_at
                    FROM `USER` u
                    INNER JOIN USER_ROLE ur
                        ON ur.user_id = u.user_id
                    INNER JOIN ROLE r
                        ON r.role_id = ur.role_id
                    WHERE r.role_name = @RoleName
                    ORDER BY u.created_at DESC;";

                using (MySqlConnection connection =
                       DatabaseConnection.Create())
                {
                    connection.Open();

                    using (MySqlCommand command =
                           new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@RoleName", "Author");

                        using (MySqlDataReader reader =
                               command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                Author author = new Author
                                {
                                    UserId = Guid.Parse(
                                        reader.GetString(
                                            reader.GetOrdinal("user_id"))),

                                    Username = reader.GetString(
                                        reader.GetOrdinal("username")),

                                    Email = reader.GetString(
                                        reader.GetOrdinal("email")),

                                    CreatedAt = reader.GetDateTime(
                                        reader.GetOrdinal("created_at"))
                                };

                                authors.Add(author);
                            }
                        }
                    }
                }

                // Cache the list for five minutes.
                ApiCache.Set(
                    ApiCache.AuthorsListKey,
                    authors,
                    TimeSpan.FromMinutes(5));

                return ResponseMessage(
                    HttpCacheHelper.CreatePrivateNoCacheResponse(
                        Request, authors));
            }
            catch (Exception)
            {
                return InternalServerError();
            }
        }
    }
}
