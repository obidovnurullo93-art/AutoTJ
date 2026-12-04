using AutoTJ.Entities;

namespace AutoTJ.Services;

public interface IJwtService
{
    Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(User user);
}
