using System;
using System.Collections.Generic;
using System.Linq;
using KnowledgeBaseCore.Contracts.Auth;
using KnowledgeBaseCore.Data.Models;
using Microsoft.Extensions.Logging;
using KnowledgeBaseCore.Data.Repositories;
using KnowledgeBaseCore.Services.Security;

namespace KnowledgeBaseCore.Services;

public sealed class LoginService
{
    private readonly UserRepository _userRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly ITokenService _tokenService;
    private readonly ILogger<LoginService> _logger;
    private static readonly EventId LoginRejectedEvent =
    new EventId(1001, "LoginRejected");
    private static readonly EventId LoginSucceededEvent =
        new EventId(1002, "LoginSucceeded");

    public LoginService(
        UserRepository userRepository,
        IPasswordHashingService passwordHashingService,
        ITokenService tokenService,
        ILogger<LoginService> logger)
    {
        _userRepository = userRepository;
        _passwordHashingService = passwordHashingService;
        _tokenService = tokenService;
        _logger = logger;
    }

    public string? Login(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserRecord? user =
            _userRepository.GetByUsername(request.Username.Trim());

        if (user is null)
        {
            _logger.LogInformation(LoginRejectedEvent, "Login rejected because the supplied credentials were invalid.");

            return null;
        }

        bool passwordIsValid =
            _passwordHashingService.VerifyPassword(
                request.Password,
                user.PasswordHash);

        if (!passwordIsValid)
        {
            _logger.LogInformation(LoginRejectedEvent, "Login rejected because the supplied credentials were invalid.");
            return null;
        }

        List<RoleRecord> userRoles =
            _userRepository.GetRolesForUser(user.UserId);

        List<string> roleNames =
            userRoles
                .Select(role => role.RoleName)
                .ToList();

        string userId =
            Convert.ToBase64String(user.UserId);

        string accessToken = _tokenService.CreateAccessToken(
            userId,
            user.Username,
            roleNames);

        _logger.LogInformation(LoginSucceededEvent,
            "User {UserId} logged in successfully.",
            userId);

        return accessToken;
    }
}