using KnowledgeBaseCore.Contracts.Auth;
using KnowledgeBaseCore.Data.Models;
using KnowledgeBaseCore.Data.Repositories;
using KnowledgeBaseCore.Services.Security;

namespace KnowledgeBaseCore.Services;

public sealed class RegistrationService
{
    private const string DefaultRoleName = "Reviewer";

    private readonly UserRepository _userRepository;
    private readonly RoleRepository _roleRepository;
    private readonly IPasswordHashingService _passwordHashingService;

    public RegistrationService(
        UserRepository userRepository,
        RoleRepository roleRepository,
        IPasswordHashingService passwordHashingService)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHashingService = passwordHashingService;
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

        return _userRepository.CreateUser(
            user,
            reviewerRole.RoleId);
    }
}