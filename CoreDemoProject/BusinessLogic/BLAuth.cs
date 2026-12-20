using System.Net;
using System.Text;
using CoreDemoProject.DbCalls;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using CoreDemoProject.Models.POCO;
using MySqlConnector;

namespace CoreDemoProject.BusinessLogic;

/// <summary>
/// Business logic contract for user registration and authentication.
/// </summary>
public interface IBLAuth
{
    Task<Response<dtoRegisterResponse>> RegisterAsync(dtoRegisterRequest request);
    Task<Response<dtoLoginResponse>> LoginAsync(dtoLoginRequest request);
}

public sealed class BLAuth : IBLAuth
{
    private readonly IDbAuth _dbAuth;
    private readonly IJwtTokenHelper _jwtTokenHelper;
    private readonly ILogger<BLAuth> _logger;

    public BLAuth(
        IDbAuth dbAuth,
        IJwtTokenHelper jwtTokenHelper,
        ILogger<BLAuth> logger)
    {
        _dbAuth = dbAuth;
        _jwtTokenHelper = jwtTokenHelper;
        _logger = logger;
    }

    public async Task<Response<dtoRegisterResponse>> RegisterAsync(dtoRegisterRequest request)
    {
        Response<string> presaveValidation = ValidateBeforePresave(request);
        if (presaveValidation.IsError)
        {
            return Response<dtoRegisterResponse>.Error(
                presaveValidation.Message!, presaveValidation.ErrorStatusCode);
        }

        UserAccount objAccount = PresaveUser(request, presaveValidation.Data!);

        Response<bool> saveValidation = ValidateBeforeSave(objAccount);
        if (saveValidation.IsError)
        {
            return Response<dtoRegisterResponse>.Error(
                saveValidation.Message!, saveValidation.ErrorStatusCode);
        }

        try
        {
            string? conflict = await SaveAsync(objAccount);
            if (conflict != null)
                return Response<dtoRegisterResponse>.Error(conflict, HttpStatusCode.Conflict);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            // Handles race conditions if two identical registrations arrive simultaneously.
            return Response<dtoRegisterResponse>.Error(
                "Username or email is already registered.", HttpStatusCode.Conflict);
        }

        _logger.LogInformation(
            "Registered user {Username} with role {Role}",
            objAccount.Username,
            objAccount.Roles[0]);

        return Response<dtoRegisterResponse>.Success(new dtoRegisterResponse
        {
            Message = "Registration successful.",
            UserId = objAccount.UserId,
            Username = objAccount.Username,
            Email = objAccount.Email,
            Roles = objAccount.Roles.ToArray()
        });
    }

    private static Response<string> ValidateBeforePresave(dtoRegisterRequest request)
    {
        string role = request.RequestedRole.Trim();
        if (string.Equals(role, "Reader", StringComparison.OrdinalIgnoreCase))
            role = "Reader";
        else if (string.Equals(role, "Author", StringComparison.OrdinalIgnoreCase))
            role = "Author";
        else
            return Response<string>.Error(
                "Public registration allows only Reader or Author.", HttpStatusCode.BadRequest);

        if (Encoding.UTF8.GetByteCount(request.Password) > 72)
            return Response<string>.Error(
                "Password must not exceed 72 UTF-8 bytes.", HttpStatusCode.BadRequest);

        return Response<string>.Success(role);
    }

    private static UserAccount PresaveUser(dtoRegisterRequest request, string role)
    {
        UserAccount objAccount = new UserAccount
        {
            UserId = Guid.NewGuid(),
            Username = request.Username.Trim(),
            Email = request.Email.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        objAccount.Roles.Add(role);
        return objAccount;
    }

    private static Response<bool> ValidateBeforeSave(UserAccount account)
    {
        if (account.UserId == Guid.Empty ||
            string.IsNullOrWhiteSpace(account.Username) ||
            string.IsNullOrWhiteSpace(account.Email) ||
            string.IsNullOrWhiteSpace(account.PasswordHash) ||
            account.Roles.Count != 1)
        {
            return Response<bool>.Error(
                "User data is invalid.", HttpStatusCode.InternalServerError);
        }

        return Response<bool>.Success(true);
    }

    private Task<string?> SaveAsync(UserAccount account)
    {
        return _dbAuth.RegisterUserAsync(
            account.UserId,
            account.Username,
            account.Email,
            account.PasswordHash,
            account.Roles[0]);
    }

    public async Task<Response<dtoLoginResponse>> LoginAsync(dtoLoginRequest request)
    {
        UserAccount? objAccount = await _dbAuth.GetAccountByIdentifierAsync(request.Identifier.Trim());

        if (objAccount == null || !BCrypt.Net.BCrypt.Verify(request.Password, objAccount.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt for {Identifier}", request.Identifier);
            return Response<dtoLoginResponse>.Error(
                "Invalid username/email or password.", HttpStatusCode.Unauthorized);
        }

        string token = _jwtTokenHelper.GenerateToken(
            objAccount.UserId,
            objAccount.Username,
            objAccount.Roles.ToArray());

        _logger.LogInformation("User {Username} logged in successfully", objAccount.Username);

        return Response<dtoLoginResponse>.Success(new dtoLoginResponse
        {
            Message = "Login successful.",
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = _jwtTokenHelper.ExpiryMinutes * 60,
            UserId = objAccount.UserId,
            Username = objAccount.Username,
            Email = objAccount.Email,
            Roles = objAccount.Roles
        });
    }
}