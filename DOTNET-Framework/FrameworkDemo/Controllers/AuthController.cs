using FrameworkDemo.Database;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net;
using System.Text;
using System.Web.Http;
using System.Web.Http.Description;

using Swashbuckle.Swagger.Annotations;

using FrameworkDemo.Caching;

namespace FrameworkDemo.Controllers
{
    [RoutePrefix("api/auth")]
    public class AuthController : ApiController
    {
        /// <summary>
        /// Registers a new account with the requested Reader or Author role.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authentication:** None (Public Endpoint).
        /// * **Password Security:** Passwords are limited to 72 UTF-8 bytes and hashed using BCrypt.
        /// * **Duplicate Checking:** Verifies username and email uniqueness before inserting.
        /// * **Role Assignment:** Accepts Reader or Author during public registration.
        /// * **Restricted Roles:** Editor, Admin, and SuperAdmin must be assigned by an authorized administrator.
        /// * **Cache Invalidation:** Clears the authors list cache when the new account receives the Author role.
        /// </remarks>
        /// <param name="request">
        /// Registration details: username, email, password, and requested Reader or Author role.
        /// </param>
        /// <returns>Confirmation details including the new user ID and assigned role.</returns>
        [HttpPost]
        [Route("register")]
        [ResponseType(typeof(RegisterResponse))]
        [SwaggerResponse(
        HttpStatusCode.Created,
        "Registration successful. Account created with the requested Reader or Author role.",
        typeof(RegisterResponse))]
            [SwaggerResponse(
        HttpStatusCode.BadRequest,
        "Validation failed, request body is missing, password exceeds 72 UTF-8 bytes, or requested role is not Reader or Author.")]
            [SwaggerResponse(
        HttpStatusCode.Conflict,
        "The requested username or email address is already registered.")]
            [SwaggerResponse(
        HttpStatusCode.InternalServerError,
        "An unexpected database or server error occurred.")]
        public IHttpActionResult Register([FromBody] RegisterRequest request)
        {
            if (request == null)
            {
                return BadRequest("Request body is required.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (String.IsNullOrWhiteSpace(request.RequestedRole))
            {
                return BadRequest("Choose Reader or Author.");
            }

            string requestedRole = request.RequestedRole.Trim();

            if (String.Equals(
                    requestedRole,
                    "Reader",
                    StringComparison.OrdinalIgnoreCase))
            {
                requestedRole = "Reader";
            }
            else if (String.Equals(
                         requestedRole,
                         "Author",
                         StringComparison.OrdinalIgnoreCase))
            {
                requestedRole = "Author";
            }
            else
            {
                return BadRequest(
                    "Public registration allows only Reader or Author.");
            }

            if (Encoding.UTF8.GetByteCount(request.Password) > 72)
            {
                return BadRequest(
                    "Password must not exceed 72 UTF-8 bytes.");
            }

            string passwordHash =
                BCrypt.Net.BCrypt.HashPassword(request.Password);

            Guid userId = Guid.NewGuid();

            try
            {
                using (MySqlConnection connection =
                    DatabaseConnection.Create())
                {
                    connection.Open();

                    // Check whether the username or email already exists.
                    string duplicateCheckQuery = @"
                        SELECT
                            EXISTS (
                                SELECT 1
                                FROM `USER`
                                WHERE username = @Username
                            ) AS UsernameExists,
                            EXISTS (
                                SELECT 1
                                FROM `USER`
                                WHERE email = @Email
                            ) AS EmailExists;";

                    bool usernameExists;
                    bool emailExists;

                    using (MySqlCommand command =
                        new MySqlCommand(
                            duplicateCheckQuery,
                            connection))
                    {
                        command.Parameters.Add(
                            "@Username",
                            MySqlDbType.VarChar,
                            100).Value = request.Username;

                        command.Parameters.Add(
                            "@Email",
                            MySqlDbType.VarChar,
                            255).Value = request.Email;

                        using (MySqlDataReader reader =
                            command.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return InternalServerError();
                            }

                            usernameExists =
                                reader.GetBoolean("UsernameExists");

                            emailExists =
                                reader.GetBoolean("EmailExists");
                        }
                    }

                    if (usernameExists && emailExists)
                    {
                        return Content(
                            HttpStatusCode.Conflict,
                            new
                            {
                                message =
                                    "Username and email are already registered."
                            });
                    }

                    if (usernameExists)
                    {
                        return Content(
                            HttpStatusCode.Conflict,
                            new
                            {
                                message = "Username is already taken."
                            });
                    }

                    if (emailExists)
                    {
                        return Content(
                            HttpStatusCode.Conflict,
                            new
                            {
                                message = "Email is already registered."
                            });
                    }

                    using (MySqlTransaction transaction =
                        connection.BeginTransaction())
                    {
                        try
                        {
                            // Retrieve the requested role ID.
                            int requestedRoleId;

                            string roleQuery = @"
                                SELECT role_id
                                FROM ROLE
                                WHERE role_name = @RoleName;";

                            using (MySqlCommand command =
                                new MySqlCommand(
                                    roleQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@RoleName",
                                    MySqlDbType.VarChar,
                                    50).Value = requestedRole;

                                object roleResult =
                                    command.ExecuteScalar();

                                if (roleResult == null ||
                                    roleResult == DBNull.Value)
                                {
                                    throw new InvalidOperationException(
                                        "The requested role is missing.");
                                }

                                requestedRoleId =
                                    Convert.ToInt32(roleResult);
                            }

                            // Insert the new user.
                            string insertUserQuery = @"
                                INSERT INTO `USER`
                                    (
                                        user_id,
                                        username,
                                        email,
                                        password_hash
                                    )
                                VALUES
                                    (
                                        UUID_TO_BIN(@UserId, 1),
                                        @Username,
                                        @Email,
                                        @PasswordHash
                                    );";

                            using (MySqlCommand command =
                                new MySqlCommand(
                                    insertUserQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@UserId",
                                    MySqlDbType.VarChar,
                                    36).Value = userId.ToString();

                                command.Parameters.Add(
                                    "@Username",
                                    MySqlDbType.VarChar,
                                    100).Value = request.Username;

                                command.Parameters.Add(
                                    "@Email",
                                    MySqlDbType.VarChar,
                                    255).Value = request.Email;

                                command.Parameters.Add(
                                    "@PasswordHash",
                                    MySqlDbType.VarChar,
                                    255).Value = passwordHash;

                                command.ExecuteNonQuery();
                            }

                            // Assign the Author role to the new user.
                            string insertRoleQuery = @"
                                INSERT INTO USER_ROLE
                                    (user_id, role_id)
                                VALUES
                                    (
                                        UUID_TO_BIN(@UserId, 1),
                                        @RoleId
                                    );";

                            using (MySqlCommand command =
                                new MySqlCommand(
                                    insertRoleQuery,
                                    connection,
                                    transaction))
                            {
                                command.Parameters.Add(
                                    "@UserId",
                                    MySqlDbType.VarChar,
                                    36).Value = userId.ToString();

                                command.Parameters.Add(
                                    "@RoleId",
                                    MySqlDbType.Int32).Value =
                                          requestedRoleId;

                                command.ExecuteNonQuery();
                            }

                            // Save both inserts together.
                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                if (requestedRole == "Author")
                {
                    ApiCache.Remove(ApiCache.AuthorsListKey);
                }

                return Content(
                    HttpStatusCode.Created,
                    new
                    {
                        message = "Registration successful.",
                        userId = userId,
                        username = request.Username,
                        email = request.Email,
                        roles = new[] { requestedRole }
                    });
            }
            catch (MySqlException exception)
            {
                // Fallback for duplicate entries caused by concurrent requests.
                if (exception.Number == 1062)
                {
                    return Content(
                        HttpStatusCode.Conflict,
                        new
                        {
                            message =
                                "Username or email is already registered."
                        });
                }

                return InternalServerError();
            }
            catch (InvalidOperationException)
            {
                return InternalServerError();
            }
        }


        /// <summary>
        /// Authenticates a user and issues a signed JWT Bearer access token.
        /// </summary>
        /// <remarks>
        /// ### Workflow Details:
        /// * **Authentication:** None (Public Endpoint).
        /// * **Identifier:** Accepts either the registered `username` or `email` in the `identifier` field.
        /// * **Password Verification:** Verifies the supplied password against the BCrypt hash.
        /// * **Token Details:** Returns a signed HMAC-SHA256 JWT containing user ID, username, and assigned role claims.
        /// * **Token Expiration:** Valid for the duration defined in `JwtExpiryMinutes` (default: 30 minutes).
        /// </remarks>
        /// <param name="request">Credentials containing username/email and plain-text password.</param>
        /// <returns>Authentication result including the JWT access token and user role claims.</returns>
        [HttpPost]
        [Route("login")]
        [ResponseType(typeof(LoginResponse))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Authentication successful. JWT access token returned.",
            typeof(LoginResponse))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "Request body is missing or validation failed.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Invalid username/email or incorrect password.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected error occurred during database lookup or token generation.")]
        public IHttpActionResult Login([FromBody] LoginRequest request)
        {
            if(request == null)
            {
                return BadRequest("Request body is required.");
            }

            if(!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            string passwordHash;
            Guid userId;
            string username;
            string email;

            try
            {

                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    string query = @"
                    SELECT
                        BIN_TO_UUID(user_id, 1) AS UserId,
                        username,
                        email,
                        password_hash
                    FROM `USER`
                    WHERE username = @Identifier
                       OR email = @Identifier
                    LIMIT 1;";

                    using (MySqlCommand command = new MySqlCommand(query,connection))
                    {
                        command.Parameters.Add("@Identifier", MySqlDbType.VarChar, 255).Value = request.Identifier;

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            if(!reader.Read())
                            {
                                return Content(
                                    HttpStatusCode.Unauthorized,
                                    new
                                    {
                                        message = "Invalid username/email or password."
                                    }
                                    );
                            }

                            userId = Guid.Parse(reader.GetString("UserId"));
                            username = reader.GetString("username");
                            email = reader.GetString("email");
                            passwordHash = reader.GetString("password_hash");
                        }
                    }
                }

                bool passwordValid = BCrypt.Net.BCrypt.Verify(request.Password, passwordHash);

                if(!passwordValid)
                {
                    return Content(
                        HttpStatusCode.Unauthorized,
                        new
                        {
                            message = "Invalid username/email or password."
                        }
                        );
                }

                List<string> roles = new List<string>();

                using (MySqlConnection connection = DatabaseConnection.Create())
                {
                    connection.Open();

                    string query = @"
                    SELECT r.role_name
                    FROM USER_ROLE ur
                    INNER JOIN ROLE r ON r.role_id = ur.role_id
                    WHERE ur.user_id = UUID_TO_BIN(@UserId, 1);";

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.Add("@UserId", MySqlDbType.VarChar, 36)
                            .Value = userId.ToString();

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                roles.Add(reader.GetString("role_name"));
                            }
                        }
                    }
                }

                string token = JwtTokenHelper.GenerateToken(
                userId,
                username,
                roles.ToArray());

                return Content(HttpStatusCode.OK, new
                {
                    message = "Login successful.",
                    accessToken = token,
                    tokenType = "Bearer",
                    expiresIn = int.Parse(
                        ConfigurationManager.AppSettings["JwtExpiryMinutes"]) * 60,
                    userId = userId,
                    username = username,
                    email = email,
                    roles = roles
                });
            }
            catch(MySqlException)
            {
                return InternalServerError();
            }
            catch(Exception)
            {
                return InternalServerError();
            }
        }
    }
}