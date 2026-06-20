using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace ProductApi.Api.Services;

public interface IUserService
{
    Task<UserAccount> RegisterAsync(string userName, string password, string role, CancellationToken cancellationToken);
    Task<UserAccount?> ValidateCredentialsAsync(string userName, string password, CancellationToken cancellationToken);
}

public sealed record UserAccount(string UserName, string PasswordHash, string PasswordSalt, string Role);

public sealed class UserService : IUserService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;
    private static readonly ConcurrentDictionary<string, UserAccount> Users = new(StringComparer.OrdinalIgnoreCase);

    public UserService(IConfiguration configuration)
    {
        var demoAdmin = configuration.GetSection("DemoAdmin");
        var userName = demoAdmin["UserName"];
        var password = demoAdmin["Password"];

        if (!string.IsNullOrWhiteSpace(userName) && !string.IsNullOrWhiteSpace(password))
        {
            var (hash, salt) = HashPassword(password);
            Users.TryAdd(userName, new UserAccount(userName, hash, salt, "Admin"));
        }
    }

    public Task<UserAccount> RegisterAsync(string userName, string password, string role, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        userName = userName.Trim();
        role = NormalizeRole(role);

        var (hash, salt) = HashPassword(password);
        var user = new UserAccount(userName, hash, salt, role);

        if (!Users.TryAdd(userName, user))
        {
            throw new InvalidOperationException("User name is already registered.");
        }

        return Task.FromResult(user);
    }

    public Task<UserAccount?> ValidateCredentialsAsync(string userName, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!Users.TryGetValue(userName.Trim(), out var user))
        {
            return Task.FromResult<UserAccount?>(null);
        }

        return Task.FromResult(VerifyPassword(password, user.PasswordHash, user.PasswordSalt) ? user : null);
    }

    private static string NormalizeRole(string? role)
    {
        return string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "User";
    }

    private static (string Hash, string Salt) HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    private static bool VerifyPassword(string password, string expectedHash, string salt)
    {
        var saltBytes = Convert.FromBase64String(salt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, Iterations, HashAlgorithmName.SHA256, HashSize);
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(expectedHash));
    }
}
