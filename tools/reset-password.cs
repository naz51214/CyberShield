// CyberShield password reset helper (for the project owner only).
// Run:  dotnet run tools/reset-password.cs
// It asks for the account email and a NEW password (hidden while typing),
// hashes the password exactly like the API does (PBKDF2, SHA-256, 100,000 iterations, "iterations.salt.hash"),
// and prints one SQL line. Paste that line in the Supabase SQL editor and run it.
// The plain password is never saved or printed anywhere.
using System.Security.Cryptography;
using System.Text;

Console.Write("Account email: ");
var email = (Console.ReadLine() ?? "").Trim().ToLowerInvariant(); // same as User.NormalizeEmail

var password = ReadHidden("New password (min 8 chars): ");
var again = ReadHidden("Type it again: ");
if (password.Length < 8) { Console.WriteLine("Password must be at least 8 characters."); return 1; }
if (password != again) { Console.WriteLine("The two passwords are not the same."); return 1; }
if (email.Length == 0 || email.Contains('\'')) { Console.WriteLine("Invalid email."); return 1; }

const int Iterations = 100_000;
var salt = RandomNumberGenerator.GetBytes(16);
var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
var stored = $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";

Console.WriteLine();
Console.WriteLine("Copy this line into the Supabase SQL editor and click Run:");
Console.WriteLine();
Console.WriteLine($"UPDATE \"Users\" SET \"PasswordHash\" = '{stored}' WHERE \"Email\" = '{email}';");
Console.WriteLine();
Console.WriteLine("Supabase should say: Success. 1 row affected. (0 rows = that email does not exist.)");
return 0;

// Reads a line without showing the characters on screen.
static string ReadHidden(string prompt)
{
    Console.Write(prompt);
    if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
    var sb = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter) break;
        if (key.Key == ConsoleKey.Backspace) { if (sb.Length > 0) { sb.Length--; Console.Write("\b \b"); } continue; }
        if (!char.IsControl(key.KeyChar)) { sb.Append(key.KeyChar); Console.Write('*'); }
    }
    Console.WriteLine();
    return sb.ToString();
}
