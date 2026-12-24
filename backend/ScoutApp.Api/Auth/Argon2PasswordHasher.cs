using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using ScoutApp.Api.Domain.Entities;

namespace ScoutApp.Api.Auth; 

///<summary>Hashowanie przez Argon2id zalecanym przez OWASP</summary>
public sealed class Argon2PasswordHasher : IPasswordHasher<AppUser>
{
    private const int MemoryKb = 19 * 1024;
    private const int Iterations = 2;
    private const int Parallelism = 1;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public string HashPassword(AppUser user, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Compute(password, salt, MemoryKb, Iterations, Parallelism, HashBytes);
        return $"$argon2id$v=19$m={MemoryKb},t={Iterations},p={Parallelism}" +
               $"${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
    {
        var parts = hashedPassword.Split('$');
        if (parts.Length != 6 || parts[1] != "argon2id") return PasswordVerificationResult.Failed;

        try
        {
            var p = parts[3].Split(',').Select(x => int.Parse(x[2..])).ToArray(); // pamięć, iteracje, wątki
            var salt = Convert.FromBase64String(parts[4]); 
            var expected = Convert.FromBase64String(parts[5]); 
            var actual = Compute(providedPassword, salt, p[0], p[1], p[2], expected.Length);

            //porównanie w stałym czasie (nie zdradza, ile bajtów się zgadza)
            if (!CryptographicOperations.FixedTimeEquals(actual, expected)) return PasswordVerificationResult.Failed;

            //hash ze starszymi parametrami -> Identity przeliczy go przy tym logowaniu
            return p[0] == MemoryKb && p[1] == Iterations && p[2] == Parallelism
                ? PasswordVerificationResult.Success
                : PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException or OverflowException)
        {
            return PasswordVerificationResult.Failed;
        }
    }

    private static byte[] Compute(string password, byte[] salt, int memoryKb, int iterations, int parallelism, int length)
    {
        using var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memoryKb,
            Iterations = iterations,
            DegreeOfParallelism = parallelism,
        };
        return argon.GetBytes(length);
    }
}
