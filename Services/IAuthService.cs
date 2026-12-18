using FileShare.Api.Models;

namespace FileShare.Api.Services;

public interface IAuthService
{
    Task<User?> RegisterAsync(string username, string password);
    Task<User?> LoginAsync(string username, string password);
    string GenerateJwtToken(User user);
}