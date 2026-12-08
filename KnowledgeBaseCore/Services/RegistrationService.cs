using KnowledgeBaseCore.Contracts.Auth;
using KnowledgeBaseCore.Data.Models;
using KnowledgeBaseCore.Data.Repositories;
using KnowledgeBaseCore.Services.Security;
using Microsoft.Extensions.Logging;

namespace KnowledgeBaseCore.Services;

public sealed class RegistrationService
{
    private const string DefaultRoleName = "Reviewer";

    private readonly UserRepository _userRepository;
    private readonly RoleRepository _roleRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly ILogger<RegistrationService> _logger;
    private static readonly EventId RegistrationSucceededEvent =
    new EventId(1003, "RegistrationSucceeded");

    public RegistrationService(
        UserRepository userRepository,
        RoleRepository roleRepository,
        IPasswordHashingService passwordHashingService,
        ILogger<RegistrationService> logger)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHashingService = passwordHashingService;
        _logger = logger;
    }

    public UserRecord Register(RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        RoleRecord? reviewerRole =
            _roleRepository.GetByName(DefaultRoleName);

        if (reviewerRole is null)
        {
            throw new InvalidOperationException(
                "The required Reviewer role does not exist in the database.");
        }

        string passwordHash =
            _passwordHashingService.HashPassword(request.Password);

        UserRecord user = new UserRecord
        {
            Username = request.Username.Trim(),
            Email = request.Email.Trim(),
            PasswordHash = passwordHash,
            Bio = request.Bio
        };

        UserRecord registeredUser  = _userRepository.CreateUser(
            user,
            reviewerRole.RoleId);

        string registeredUserId = Convert.ToBase64String(registeredUser.UserId);

        _logger.LogInformation(RegistrationSucceededEvent,
            "User {UserId} registered successfully with role {RoleName}.",
            registeredUserId,
            reviewerRole.RoleName);

        return registeredUser;
    }
}