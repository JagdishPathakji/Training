using System;
using System.Collections.Generic;
using System.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace FrameworkDemo.Helpers
{
    public class JwtTokenHelper
    {
        public static string GenerateToken(
            Guid userId,
            string username,
            string[] roles)
        {
            // Read JWT settings from Web.config
            string secretKey =
                ConfigurationManager.AppSettings["JwtSecretKey"];

            string issuer =
                ConfigurationManager.AppSettings["JwtIssuer"];

            string audience =
                ConfigurationManager.AppSettings["JwtAudience"];

            int expiryMinutes = int.Parse(
                ConfigurationManager.AppSettings["JwtExpiryMinutes"]);

            // Convert the Base64 secret into its original bytes
            byte[] keyBytes = Convert.FromBase64String(secretKey);

            // Create claims for the authenticated user
            List<Claim> claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    userId.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    username)
            };

            // Add each role as a claim
            foreach (string role in roles)
            {
                claims.Add(
                    new Claim(ClaimTypes.Role, role));
            }

            // Define how the token is signed
            SigningCredentials credentials = new SigningCredentials(
                new SymmetricSecurityKey(keyBytes),
                SecurityAlgorithms.HmacSha256);

            // Set the token's creation and expiry times
            DateTime now = DateTime.UtcNow;
            DateTime expiry = now.AddMinutes(expiryMinutes);

            // Create the JWT
            JwtSecurityToken token = new JwtSecurityToken(
                issuer,
                audience,
                claims,
                now,
                expiry,
                credentials);

            // Convert the JWT into its string representation
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
