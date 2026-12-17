using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Services;

public static class AuthenticationService
{
    private const int PasswordIterations = 310_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static bool HasAdministrator()
    {
        using var db = new AirlineDbContext();
        return db.Users.Any(user => user.Role == "Administrator" && user.IsActive &&
            (!string.IsNullOrWhiteSpace(user.PasswordHash) ||
             !string.IsNullOrWhiteSpace(user.GoogleSubject)));
    }

    public static User? SignIn(string email, string password)
    {
        string normalizedEmail = NormalizeEmail(email);
        using var db = new AirlineDbContext();
        var user = db.Users.FirstOrDefault(candidate =>
            candidate.Email.ToLower() == normalizedEmail);

        if (user == null || !user.IsActive ||
            !VerifyPassword(password, user.PasswordHash))
            return null;

        return user;
    }

    public static User CreateStaffAccount(string fullName, string email, string password)
    {
        ValidateName(fullName);
        ValidateEmail(email);
        ValidatePassword(password);
        string normalizedEmail = NormalizeEmail(email);

        using var db = new AirlineDbContext();
        if (db.Users.Any(user => user.Email.ToLower() == normalizedEmail))
            throw new InvalidOperationException("An account already uses this email address.");

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = normalizedEmail,
            Role = "Staff",
            AuthProvider = "Local",
            PasswordHash = HashPassword(password),
            IsActive = true
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public static User CreateInitialAdministrator(string fullName, string email, string password)
    {
        ValidateName(fullName);
        ValidateEmail(email);
        ValidatePassword(password);
        string normalizedEmail = NormalizeEmail(email);

        using var db = new AirlineDbContext();
        if (db.Users.Any(user => user.Role == "Administrator" && user.IsActive &&
            (!string.IsNullOrWhiteSpace(user.PasswordHash) ||
             !string.IsNullOrWhiteSpace(user.GoogleSubject))))
            throw new InvalidOperationException("Administrator setup has already been completed.");

        var existing = db.Users.FirstOrDefault(user => user.Email.ToLower() == normalizedEmail);
        if (existing == null)
        {
            existing = new User { Email = normalizedEmail };
            db.Users.Add(existing);
        }

        existing.FullName = fullName.Trim();
        existing.Role = "Administrator";
        existing.IsActive = true;
        existing.AuthProvider = "Local";
        existing.PasswordHash = HashPassword(password);
        db.SaveChanges();
        return existing;
    }

    public static User SignInWithGoogle(string email, string fullName, string subject)
    {
        ValidateEmail(email);
        if (string.IsNullOrWhiteSpace(subject))
            throw new InvalidOperationException("Google did not return an account identifier.");

        string normalizedEmail = NormalizeEmail(email);
        using var db = new AirlineDbContext();
        var user = db.Users.FirstOrDefault(candidate => candidate.GoogleSubject == subject)
            ?? db.Users.FirstOrDefault(candidate => candidate.Email.ToLower() == normalizedEmail);

        if (user == null)
        {
            user = new User
            {
                FullName = string.IsNullOrWhiteSpace(fullName) ? normalizedEmail : fullName.Trim(),
                Email = normalizedEmail,
                Role = "Staff",
                AuthProvider = "Google",
                GoogleSubject = subject,
                IsActive = true
            };
            db.Users.Add(user);
        }
        else
        {
            if (!user.IsActive)
                throw new InvalidOperationException("This SkyNex account is inactive. Contact an administrator.");
            if (!string.IsNullOrWhiteSpace(user.GoogleSubject) && user.GoogleSubject != subject)
                throw new InvalidOperationException("This email is already linked to another Google account.");

            user.GoogleSubject = subject;
            user.Email = normalizedEmail;
            if (!string.IsNullOrWhiteSpace(fullName))
                user.FullName = fullName.Trim();
            user.AuthProvider = string.IsNullOrWhiteSpace(user.PasswordHash) ? "Google" : "Local + Google";
        }

        db.SaveChanges();
        return user;
    }

    public static string HashPassword(string password)
    {
        ValidatePassword(password);
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, PasswordIterations, HashAlgorithmName.SHA256, HashSize);
        return $"pbkdf2-sha256${PasswordIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string encodedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(encodedHash))
            return false;

        string[] parts = encodedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" ||
            !int.TryParse(parts[1], out int iterations) || iterations < 100_000 || iterations > 1_000_000)
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static void ValidateName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 2)
            throw new InvalidOperationException("Enter your full name.");
    }

    private static void ValidateEmail(string email)
    {
        string value = email?.Trim() ?? "";
        int at = value.IndexOf('@');
        if (at < 1 || at == value.Length - 1 || !value[(at + 1)..].Contains('.'))
            throw new InvalidOperationException("Enter a valid email address.");
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 10)
            throw new InvalidOperationException("Use a password with at least 10 characters.");
    }

    private static string NormalizeEmail(string email) => (email ?? "").Trim().ToLowerInvariant();
}
