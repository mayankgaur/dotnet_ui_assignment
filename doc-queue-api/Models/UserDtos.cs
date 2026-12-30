namespace DocQueue.Api.Models;

public sealed record CreateUserRequest(string UserId, string FullName, string Role, bool Active = true);

public sealed record UpdateUserRequest(string FullName, string Role, bool Active);

public sealed record UserDto(string UserId, string FullName, string Role, bool Active);
