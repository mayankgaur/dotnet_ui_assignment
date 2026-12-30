using System.Collections.Concurrent;
using DocQueue.Api.Models;

namespace DocQueue.Api.Services;

public sealed class UserStore
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Operator", "Reviewer", "Admin"
    };

    private readonly ILogger<UserStore> _logger;
    private readonly ConcurrentDictionary<string, UserDto> _users = new(StringComparer.OrdinalIgnoreCase);

    public UserStore(ILogger<UserStore> logger)
    {
        _logger = logger;
        Seed(new UserDto("u-01", "A. Kulkarni", "Operator", true));
        Seed(new UserDto("u-02", "R. Nair", "Reviewer", false));
        Seed(new UserDto("u-03", "M. Deshmukh", "Admin", true));
    }

    public IReadOnlyList<UserDto> GetAll() =>
        _users.Values.OrderBy(u => u.UserId, StringComparer.OrdinalIgnoreCase).ToList();

    public UserDto? GetById(string userId) =>
        _users.TryGetValue(userId, out var user) ? user : null;

    public (UserDto? User, string? Error) Create(CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.FullName))
        {
            return (null, "UserId and FullName are required.");
        }

        if (!AllowedRoles.Contains(request.Role))
        {
            return (null, "Role must be Operator, Reviewer, or Admin.");
        }

        var normalizedRole = AllowedRoles.First(r => r.Equals(request.Role, StringComparison.OrdinalIgnoreCase));
        var dto = new UserDto(request.UserId.Trim(), request.FullName.Trim(), normalizedRole, request.Active);

        if (!_users.TryAdd(dto.UserId, dto))
        {
            return (null, $"User '{dto.UserId}' already exists.");
        }

        _logger.LogInformation("Created user {UserId} ({Role})", dto.UserId, dto.Role);
        return (dto, null);
    }

    public (UserDto? User, string? Error) Update(string userId, UpdateUserRequest request)
    {
        if (!_users.TryGetValue(userId, out var existing))
        {
            return (null, null);
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || !AllowedRoles.Contains(request.Role))
        {
            return (null, "Valid FullName and Role (Operator, Reviewer, Admin) are required.");
        }

        var normalizedRole = AllowedRoles.First(r => r.Equals(request.Role, StringComparison.OrdinalIgnoreCase));
        var updated = existing with
        {
            FullName = request.FullName.Trim(),
            Role = normalizedRole,
            Active = request.Active
        };

        _users[userId] = updated;
        _logger.LogInformation("Updated user {UserId} (Role={Role}, Active={Active})", userId, updated.Role, updated.Active);
        return (updated, null);
    }

    public bool Delete(string userId)
    {
        var removed = _users.TryRemove(userId, out _);
        if (removed)
        {
            _logger.LogInformation("Deleted user {UserId}", userId);
        }
        return removed;
    }

    private void Seed(UserDto user) => _users[user.UserId] = user;
}
