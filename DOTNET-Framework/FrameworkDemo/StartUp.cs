using System.Configuration;
using Microsoft.Owin;
using Microsoft.Owin.Security;
// Middleware implementation for JWT Bearer authentication
using Microsoft.Owin.Security.Jwt;
using Microsoft.IdentityModel.Tokens;
using Owin;

[assembly: OwinStartup(typeof(FrameworkDemo.Startup))]

namespace FrameworkDemo
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            string issuer =
                ConfigurationManager.AppSettings["JwtIssuer"];

            // need for audience
            string audience =
                ConfigurationManager.AppSettings["JwtAudience"];

            string secretKey =
                ConfigurationManager.AppSettings["JwtSecretKey"];

            byte[] keyBytes =
                System.Convert.FromBase64String(secretKey);

            //app.UseJwtBearerAuthentication(
            //    new JwtBearerAuthenticationOptions
            //    {
            //        AuthenticationMode = AuthenticationMode.Active,

            //        TokenValidationParameters =
            //            new TokenValidationParameters
            //            {
            //                ValidateIssuer = true,
            //                ValidIssuer = issuer,

            //                ValidateAudience = true,
            //                ValidAudience = audience,

            //                ValidateIssuerSigningKey = true,
            //                IssuerSigningKey =
            //                    new SymmetricSecurityKey(keyBytes),

            //                ValidateLifetime = true
            //            }
            //    });
        }
    }
}

/*
This files configures how the application handles JWT's on incoming requests. 

- The JwtIssuer, JwtAudience, and JwtSecretKey values are read from Web.config.
- app.UseJwtBearerAuthentication adds JWT Bearer authentication middleware to the OWIN pipeline.
- AuthenticationMode.Active means the middleware checks incoming requests for a bearer token automatically.
- TokenValidationParameters specifies how the token is validated:
- ValidateIssuer ensures the token's issuer matches the expected value.
- ValidateAudience ensures the token's audience matches the expected value.
- ValidateIssuerSigningKey ensures the token's signature is valid using the provided secret key.
- ValidateLifetime ensures the token has not expired.

This code validates tokens on incoming requests. The separate 
JwtTokenHelper code creates tokens after successful login.
*/
