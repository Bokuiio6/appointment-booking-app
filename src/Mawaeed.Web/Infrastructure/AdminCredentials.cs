using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace Mawaeed.Web.Infrastructure;

public class AdminOptions
{
    public const string SectionName = "Admin";

    public string Username { get; set; } = "admin";

    /// <summary>ملح عشوائي (Base64) مستخدم مع PBKDF2.</summary>
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>هاش الباسورد بـ PBKDF2-SHA256 (Base64).</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public int Iterations { get; set; } = 120_000;
}

public static class AdminPolicy
{
    public const string Name = "Admin";
    public const string Scheme = "AdminCookie";
    public const string RoleClaim = "role";
    public const string AdminRole = "admin";
}

/// <summary>
/// التحقق من باسورد لوحة التحكم. الباسورد مش متخزن نص صريح في أي مكان،
/// بيتخزن هاش PBKDF2 مع ملح، والمقارنة بتحصل في وقت ثابت.
/// </summary>
public class AdminCredentials
{
    private readonly AdminOptions _options;

    public AdminCredentials(IOptions<AdminOptions> options)
    {
        _options = options.Value;
    }

    public bool Verify(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (!string.Equals(username.Trim(), _options.Username, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrEmpty(_options.PasswordHash) || string.IsNullOrEmpty(_options.PasswordSalt))
        {
            return false;
        }

        var salt = Convert.FromBase64String(_options.PasswordSalt);
        var expected = Convert.FromBase64String(_options.PasswordHash);
        var actual = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            _options.Iterations,
            HashAlgorithmName.SHA256,
            expected.Length);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
