using FrameworkDemo.Helpers;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Filters;
using System.Web.Http.Results;

namespace FrameworkDemo.Filters
{
    // This tells C# where and how we can use our custom attribute.
    // AttributeUsage - A built-in C# attribute that defines rules for using another attribute.
    // AttributeTargets.Class - Allows applying our filter to a class.
    // AttributeTargets.Method - Allows applying our filter to a method.
    // AllowMultiple = false - Prevents applying the same attribute multiple times to the same class or method.

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method,AllowMultiple = false)]
    public class JwtAuthenticationAttribute : Attribute, IAuthenticationFilter
    {
        // This is a read-only property using expression-bodied syntax.
        public bool AllowMultiple => false;

        public Task AuthenticateAsync(
            HttpAuthenticationContext context,
            CancellationToken cancellationToken)
        {
            var authorization =
                context.Request.Headers.Authorization;

            if (authorization == null ||
                !String.Equals(
                    authorization.Scheme,
                    "Bearer",
                    StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            try
            {
                string issuer =
                    ConfigurationManager.AppSettings["JwtIssuer"];

                string audience =
                    ConfigurationManager.AppSettings["JwtAudience"];

                string secret =
                    ConfigurationManager.AppSettings["JwtSecretKey"];

                byte[] key = Convert.FromBase64String(secret);

                // 	JWT validation rules

                var parameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,

                    ValidateAudience = true,
                    ValidAudience = audience,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey =
                    // 	Wraps the secret key bytes	
                        new SymmetricSecurityKey(key),

                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ValidateLifetime = true,

                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };


                // 	JWT processing class
                // 	Its ValidateToken() method validates the token
                var handler = new JwtSecurityTokenHandler();

                // 	Base type representing a security token
                // 	Receives the validated token through out
                SecurityToken validatedToken;
                
                ClaimsPrincipal principal =
                    handler.ValidateToken(
                        authorization.Parameter,
                        parameters,
                        out validatedToken);

                // 	Represents a JWT specifically
                // 	Lets us inspect JWT information such as its signing algorithm
                var jwt = validatedToken as JwtSecurityToken;

                if (jwt == null ||
                    jwt.Header.Alg != SecurityAlgorithms.HmacSha256)
                {
                    SetUnauthorized(context);
                    return Task.CompletedTask;
                }

                context.Principal = principal;
            }
            catch (SecurityTokenException)
            {
                SetUnauthorized(context);
            }
            catch (ArgumentException)
            {
                SetUnauthorized(context);
            }

            return Task.CompletedTask;
        }

        public Task ChallengeAsync(
            HttpAuthenticationChallengeContext context,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        private void SetUnauthorized(
            HttpAuthenticationContext context)
        {
            context.ErrorResult =
                new ResponseMessageResult(
                    context.Request.CreateResponse(
                        HttpStatusCode.Unauthorized,
                        Response<object>.Error(
                            "Invalid or expired token.",
                            HttpStatusCode.Unauthorized)));
        }
    }
}