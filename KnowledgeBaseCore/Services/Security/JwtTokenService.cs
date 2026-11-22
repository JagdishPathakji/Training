using System;
using System.Collections.Generic;
/*
using System.IdentityModel.Tokens.Jwt; -  provides the JWT-specific classes used later to construct and serialize a token. 

using System.Security.Claims; - provides Claim and ClaimTypes, which represent information put inside the token.

using Microsoft.Extensions.Configuration; - provides IConfiguration, used to read the JWT settings.

using Microsoft.IdentityModel.Tokens; - provides the signing key, signing credentials, and algorithm definitions.
*/
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace KnowledgeBaseCore.Services.Security;

public sealed class JwtTokenService : ITokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string CreateAccessToken(
        string userId,
        string username,
        IEnumerable<string> roles)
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

        byte[] signingKeyBytes;

        try
        {
            signingKeyBytes = Convert.FromBase64String(signingKeyBase64);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must contain a valid Base64 value.",
                exception);
        }

        if (signingKeyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must decode to at least 32 bytes.");
        }

        /*
        signingKeyBytes is the random key we decoded from Base64. SymmetricSecurityKey wraps those bytes in the key type the JWT library expects. 

        Symmetric means the same secret key is used to sign a token and verify its signature. The API uses this key to validate incoming tokens in Program.cs. The key itself is never placed inside the token.
        */
        SymmetricSecurityKey signingKey =
            new SymmetricSecurityKey(signingKeyBytes);

        /*
        SigningCredentials brings together two things needed to sign the token:
        - signingKey: the secret key.
        - SecurityAlgorithms.HmacSha256: the signing algorithm.
        */
        SigningCredentials signingCredentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        /*
        A claim is a piece of information the token assets about the logged in user.
        - JwtRegisteredClaimNames.Sub: the subject of the token, which is the user ID.
        - ClaimTypes.NameIdentifier: adds claim commonly used to identify the current user. It has same value as sub, so the user ID is represented twice.
        - ClaimTypes.Name: adds the username.
        - JwtRegisteredClaimNames.Jti: adds a unique identifier for the token, which is a new GUID. This is useful for logging and debugging.
        */
        /*
        Claim	                        What it tells the API
        User ID (sub / NameIdentifier)	Which user made the request
        Username (Name)	                What name to associate with that user
        Role (Role)                 	What that user is allowed to access
        Token ID (jti)	                Which particular token this is 
        */
        /*
        The API uses these claims after validating the token. ASP.NET Core builds the request’s User identity from them. For example, [Authorize(Roles = "Reviewer")] checks the role claim; it doesn’t need to ask the database for the user’s role on every request. 
        */
        List<Claim> claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, username),
            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

        foreach (string role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        DateTime issuedAt = DateTime.UtcNow;
        DateTime expiresAt = issuedAt.AddMinutes(15);

        JwtSecurityToken jwt = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: issuedAt,
            expires: expiresAt,
            signingCredentials: signingCredentials);

        /*
        JwtSecurityTokenHandler is the library component that processes JWTs. WriteToken(jwt) serializes the token and uses its signing credentials to produce the final string, which looks like three Base64URL-encoded parts separated by periods: 
        */
        JwtSecurityTokenHandler tokenHandler =
            new JwtSecurityTokenHandler();

        return tokenHandler.WriteToken(jwt);
    }
}