using System;
using System.Collections.Generic;
using System.Linq;
using KnowledgeBaseCore.Contracts.Auth;
using KnowledgeBaseCore.Data.Models;
using KnowledgeBaseCore.Data.Repositories;
using KnowledgeBaseCore.Services.Security;

namespace KnowledgeBaseCore.Services;

public sealed class LoginService
{
    private readonly UserRepository _userRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly ITokenService _tokenService;

    public LoginService(
        UserRepository userRepository,
        IPasswordHashingService passwordHashingService,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _passwordHashingService = passwordHashingService;
        _tokenService = tokenService;
    }

    public string? Login(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        UserRecord? user =
            _userRepository.GetByUsername(request.Username.Trim());

        if (user is null)
        {
            return null;
        }

        bool passwordIsValid =
            _passwordHashingService.VerifyPassword(
                request.Password,
                user.PasswordHash);

        if (!passwordIsValid)
        {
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

        return _tokenService.CreateAccessToken(
            userId,
            user.Username,
            roleNames);
    }
}