using System.Text.RegularExpressions;
using LoanCalculatorApp.Models;

namespace LoanCalculatorApp.Services;

/// <summary>Account rules (sign up, log in, recovery, admin edits). UI-free so it can be tested.</summary>
public sealed partial class AccountService(DataStore store)
{
    public const int MinPasswordLength = 6;

    public static readonly IReadOnlyList<string> SecurityQuestions =
    [
        "Si quhej kafsha juaj e parë shtëpiake?",
        "Në cilin qytet keni lindur?",
        "Si quhej shkolla juaj fillore?",
        "Cili është ushqimi juaj i preferuar?",
        "Si quhej shoku/shoqja juaj më e mirë e fëmijërisë?",
    ];

    public DataStore Store => store;

    [GeneratedRegex("^[A-Za-z0-9._-]{3,20}$")]
    private static partial Regex UsernamePattern();

    public string? ValidateNewUsername(string username, UserAccount? except = null)
    {
        username = username.Trim();
        if (!UsernamePattern().IsMatch(username))
            return "Emri duhet të ketë 3–20 shkronja latine, numra ose . _ -";
        if (string.Equals(username, store.Data.AdminUsername, StringComparison.OrdinalIgnoreCase))
            return "Ky emër është i rezervuar.";
        var existing = store.FindUser(username);
        if (existing is not null && existing != except)
            return "Ky emër përdoruesi tashmë ekziston.";
        return null;
    }

    public static string? ValidatePassword(string password) =>
        password.Length < MinPasswordLength
            ? $"Fjalëkalimi duhet të ketë të paktën {MinPasswordLength} karaktere."
            : null;

    public UserAccount Register(string username, string password, string question, string answer)
    {
        var error = ValidateNewUsername(username) ?? ValidatePassword(password)
                    ?? (string.IsNullOrWhiteSpace(answer) ? "Përgjigjja nuk mund të jetë bosh." : null);
        if (error is not null) throw new InvalidOperationException(error);

        var user = new UserAccount
        {
            Username = username.Trim(),
            PasswordHash = PasswordHasher.Hash(password),
            SecurityQuestion = question,
            SecurityAnswerHash = PasswordHasher.Hash(NormalizeAnswer(answer)),
            CreatedAt = DateTime.Now,
        };
        store.Data.Users.Add(user);
        store.Save();
        return user;
    }

    public UserAccount? Authenticate(string username, string password)
    {
        var user = store.FindUser(username);
        return user is not null && PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
    }

    public bool CheckSecurityAnswer(UserAccount user, string answer) =>
        PasswordHasher.Verify(NormalizeAnswer(answer), user.SecurityAnswerHash);

    public void SetPassword(UserAccount user, string newPassword)
    {
        var error = ValidatePassword(newPassword);
        if (error is not null) throw new InvalidOperationException(error);
        user.PasswordHash = PasswordHasher.Hash(newPassword);
        store.Save();
    }

    public void Rename(UserAccount user, string newUsername)
    {
        var error = ValidateNewUsername(newUsername, except: user);
        if (error is not null) throw new InvalidOperationException(error);
        user.Username = newUsername.Trim();
        store.Save();
    }

    public void Delete(UserAccount user)
    {
        store.Data.Users.Remove(user);
        store.Save();
    }

    public bool AuthenticateAdmin(string username, string password) =>
        string.Equals(username.Trim(), store.Data.AdminUsername, StringComparison.OrdinalIgnoreCase)
        && PasswordHasher.Verify(password, store.Data.AdminPasswordHash);

    public void SetAdminPassword(string newPassword)
    {
        var error = ValidatePassword(newPassword);
        if (error is not null) throw new InvalidOperationException(error);
        store.Data.AdminPasswordHash = PasswordHasher.Hash(newPassword);
        store.Data.AdminUsingDefaultPassword = false;
        store.Save();
    }

    private static string NormalizeAnswer(string answer) => answer.Trim().ToLowerInvariant();
}
