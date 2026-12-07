using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace Taskify.Identity.Services;

/// <summary>
/// Generates a standard salted Identity password hash from hidden terminal input.
/// </summary>
public static class PasswordHashCommand
{
    /// <summary>
    /// Prompts for a password without echoing terminal input and writes only its salted hash.
    /// </summary>
    public static void Run()
    {
        Console.Error.Write("Enter password (input is hidden): ");
        var password = ReadPassword();
        Console.Error.WriteLine();
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("A nonblank password is required.");
        }

        var hash = new PasswordHasher<object>().HashPassword(new object(), password);
        Console.WriteLine(hash);
    }

    /// <summary>
    /// Reads password input without terminal echo when attached to a console.
    /// </summary>
    private static string ReadPassword()
    {
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? string.Empty;
        }

        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
    }
}
