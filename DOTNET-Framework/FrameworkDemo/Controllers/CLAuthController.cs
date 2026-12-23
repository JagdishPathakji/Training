using FrameworkDemo.BusinessLogic;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models.DTO;
using System;
using System.Net;
using System.Web.Http;
using System.Web.Http.Description;

using Swashbuckle.Swagger.Annotations;

using FrameworkDemo.Caching;

namespace FrameworkDemo.Controllers
{
    [RoutePrefix("api/auth")]
    public class CLAuthController : ApiController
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
        [ResponseType(typeof(Response<dtoRegisterResponse>))]
        [SwaggerResponse(
        HttpStatusCode.Created,
        "Registration successful. Account created with the requested Reader or Author role.",
        typeof(Response<dtoRegisterResponse>))]
            [SwaggerResponse(
        HttpStatusCode.BadRequest,
        "Validation failed, request body is missing, password exceeds 72 UTF-8 bytes, or requested role is not Reader or Author.")]
            [SwaggerResponse(
        HttpStatusCode.Conflict,
        "The requested username or email address is already registered.")]
            [SwaggerResponse(
        HttpStatusCode.InternalServerError,
        "An unexpected database or server error occurred.")]
        public IHttpActionResult Register([FromBody] dtoRegisterRequest request)
        {
            try
            {
                FrameworkDemo.Helpers.Response<dtoRegisterResponse> result = BLAuth.Register(request);
                if (result.IsError)
                    return Content(result.ErrorStatusCode.Value,
                        Response<object>.Error(result.Message, result.ErrorStatusCode.Value));
                return Content(HttpStatusCode.Created, result);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return Content(HttpStatusCode.InternalServerError,
                    Response<object>.Error("An unexpected registration error occurred.", HttpStatusCode.InternalServerError));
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
        [ResponseType(typeof(Response<dtoLoginResponse>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Authentication successful. JWT access token returned.",
            typeof(Response<dtoLoginResponse>))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "Request body is missing or validation failed.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Invalid username/email or incorrect password.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected error occurred during database lookup or token generation.")]
        public IHttpActionResult Login([FromBody] dtoLoginRequest request)
        {
            try
            {
                FrameworkDemo.Helpers.Response<dtoLoginResponse> result = BLAuth.Login(request);
                if (result.IsError)
                    return Content(result.ErrorStatusCode.Value,
                        Response<object>.Error(result.Message, result.ErrorStatusCode.Value));
                return Content(HttpStatusCode.OK, result);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
                return Content(HttpStatusCode.InternalServerError,
                    Response<object>.Error("An unexpected login error occurred.", HttpStatusCode.InternalServerError));
            }
        }

        /// <summary>
        /// Generates a new access token and refresh token.
        /// </summary>
        /// <param name="request">
        /// The refresh token received during login or the previous refresh.
        /// </param>
        /// <returns>New access and refresh tokens.</returns>
        [HttpPost]
        [Route("refresh")]
        [ResponseType(typeof(Response<dtoLoginResponse>))]
        [SwaggerResponse(
            HttpStatusCode.OK,
            "Tokens refreshed successfully.",
            typeof(Response<dtoLoginResponse>))]
        [SwaggerResponse(
            HttpStatusCode.BadRequest,
            "Refresh token is missing.")]
        [SwaggerResponse(
            HttpStatusCode.Unauthorized,
            "Refresh token is invalid, expired, or already used.")]
        [SwaggerResponse(
            HttpStatusCode.InternalServerError,
            "An unexpected server error occurred.")]
        public IHttpActionResult Refresh(
            [FromBody] dtoRefreshTokenRequest request)
        {
            try
            {
                Response<dtoLoginResponse> result =
                    BLAuth.Refresh(request);

                if (result.IsError)
                {
                    return Content(
                        result.ErrorStatusCode.Value,
                        Response<object>.Error(
                            result.Message,
                            result.ErrorStatusCode.Value));
                }

                return Content(HttpStatusCode.OK, result);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);

                return Content(
                    HttpStatusCode.InternalServerError,
                    Response<object>.Error(
                        "An unexpected token refresh error occurred.",
                        HttpStatusCode.InternalServerError));
            }
        }

        /// <summary>
        /// Revokes refresh tokens belonging to the current login session.
        /// </summary>
        [HttpPost]
        [Route("logout")]
        [ResponseType(typeof(Response<bool>))]
        [SwaggerResponse(HttpStatusCode.OK, "Session logged out successfully.")]
        [SwaggerResponse(HttpStatusCode.BadRequest, "Refresh token is required.")]
        [SwaggerResponse(HttpStatusCode.Unauthorized, "Invalid or revoked refresh token.")]
        [SwaggerResponse(HttpStatusCode.InternalServerError, "An unexpected error occurred.")]
        public IHttpActionResult Logout(
            [FromBody] dtoRefreshTokenRequest request)
        {
            try
            {
                Response<bool> result = BLAuth.Logout(request);

                if (result.IsError)
                {
                    return Content(
                        result.ErrorStatusCode.Value,
                        Response<object>.Error(
                            result.Message,
                            result.ErrorStatusCode.Value));
                }

                return Content(HttpStatusCode.OK, result);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);

                return Content(
                    HttpStatusCode.InternalServerError,
                    Response<object>.Error(
                        "An unexpected logout error occurred.",
                        HttpStatusCode.InternalServerError));
            }
        }
    }
}
