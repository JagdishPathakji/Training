using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CoreDemoProject.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CoreDemoProject.Helpers;
/*
Audience in JWT: 
    Suppose your company has two APIs using the same Auth server:
        KnowledgeBaseAPI (aud = "kb-api")
        BillingAPI (aud = "billing-api")

    If a user logs in and gets a token meant only for kb-api, and tries to send that same token to BillingAPI, ValidateAudience = true blocks it because "kb-api" != "billing-api".
*/


/// <summary>
/// Generates signed HS256 JWT access tokens from validated JwtOptions.
/// </summary>
public interface IJwtTokenHelper
{
    string GenerateToken(Guid userId, string username, string[] roles);
    int ExpiryMinutes { get; }
}

public sealed class JwtTokenHelper : IJwtTokenHelper
{
    private readonly JwtOptions _options;

    public JwtTokenHelper(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    // This is just a short way of writing a read-only get property.
    public int ExpiryMinutes => _options.ExpiryMinutes;

    public string GenerateToken(Guid userId, string username, string[] roles)
    {
        // SecretKey in appsettings.json is a 32-byte random key encoded as Base64 text. This converts it back into the raw 32 bytes (256 bits) required by HMAC-SHA256.
        byte[] keyBytes = Convert.FromBase64String(_options.SecretKey);

        // Claims are key-value facts baked into the token's payload
        List<Claim> lstClaims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, username)
        };

        foreach (string role in roles)
        {
            lstClaims.Add(new Claim(ClaimTypes.Role, role));
        }

        // Combines SymmetricSecurityKey + SecurityAlgorithms.HmacSha256 into one object.
        // Tells the JWT generator: "Sign this token using this key and this algorithm."
        SigningCredentials credentials = new SigningCredentials(
            // Wraps your raw secret byte[] into a .NET cryptographic key object.
            new SymmetricSecurityKey(keyBytes),
            // A built-in constants class containing standard algorithm strings.
            SecurityAlgorithms.HmacSha256);

        DateTime now = DateTime.UtcNow;
        DateTime expiry = now.AddMinutes(_options.ExpiryMinutes);


        // Represents the actual JWT structure in C# before turning it into text
        JwtSecurityToken token = new JwtSecurityToken(
            _options.Issuer,
            _options.Audience,
            lstClaims,
            now,
            expiry,
            credentials);

        // new JwtSecurityTokenHandler().WriteToken(token) encodes all of that into the compact header.payload.signature string.
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}