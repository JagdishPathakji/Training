using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DotNetCore.Models;
using Microsoft.IdentityModel.Tokens;

namespace DotNetCore.Services
{
    public class JwtTokenService : ITokenService
    {
        private readonly IConfiguration _configuration;

        public JwtTokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string CreateAccessToken(UserAccount user)
        {
            string issuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "Missing configuration: Jwt:Issuer");

            string audience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException(
                    "Missing configuration: Jwt:Audience");

            string signingKeyBase64 = _configuration["Jwt:SigningKey"]
                ?? throw new InvalidOperationException(
                    "Missing configuration: Jwt:SigningKey");

            byte[] signingKeyBytes =
                Convert.FromBase64String(signingKeyBase64);

            SymmetricSecurityKey signingKey =
                new SymmetricSecurityKey(signingKeyBytes);

            SigningCredentials signingCredentials =
                new SigningCredentials(
                    signingKey,
                    SecurityAlgorithms.HmacSha256);

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId),
                new Claim(ClaimTypes.Name, user.Username)
            };

            claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

            DateTime issuedAt = DateTime.UtcNow;
            DateTime expiresAt = issuedAt.AddMinutes(15);

            JwtSecurityToken jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: issuedAt,
                expires: expiresAt,
                signingCredentials: signingCredentials);

            JwtSecurityTokenHandler tokenHandler =
                new JwtSecurityTokenHandler();

            return tokenHandler.WriteToken(jwt);
        }
    }
}
