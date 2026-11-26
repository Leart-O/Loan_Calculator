namespace LoanCalculatorApp.Models;

/// <summary>Everything the application persists between runs.</summary>
public sealed class AppData
{
    public int Version { get; set; } = 2;
    public string AdminUsername { get; set; } = "admin";
    public string AdminPasswordHash { get; set; } = "";
    public bool AdminUsingDefaultPassword { get; set; } = true;
    public List<UserAccount> Users { get; set; } = new();

    /// <summary>How many units of each currency one euro buys (indicative, editable by the admin).</summary>
    public Dictionary<string, decimal> ExchangeRates { get; set; } = Currencies.DefaultRates();
}

public sealed class UserAccount
{
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string SecurityQuestion { get; set; } = "";
    public string SecurityAnswerHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<LoanRecord> Loans { get; set; } = new();
}

public sealed class LoanRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal AnnualRate { get; set; }
    public int Months { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public sealed record CurrencyInfo(string Code, string Symbol, string Name, decimal DefaultRate);

public static class Currencies
{
    public const string BaseCode = "EUR";
    public const string BaseSymbol = "€";

    public static readonly IReadOnlyList<CurrencyInfo> Supported =
    [
        new("USD", "$", "Dollar amerikan", 1.10m),
        new("GBP", "£", "Paund britanik", 0.85m),
        new("CHF", "CHF", "Frang zviceran", 0.94m),
        new("ALL", "L", "Lek shqiptar", 98.00m),
        new("MKD", "den", "Denar maqedonas", 61.50m),
    ];

    public static Dictionary<string, decimal> DefaultRates() =>
        Supported.ToDictionary(c => c.Code, c => c.DefaultRate);
}
