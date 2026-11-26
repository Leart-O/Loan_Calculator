using System.Text.Json;
using LoanCalculatorApp.Models;

namespace LoanCalculatorApp.Services;

/// <summary>Loads and saves <see cref="AppData"/> as JSON on disk.</summary>
public sealed class DataStore
{
    public const string DefaultAdminPassword = "admin";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string FilePath { get; }
    public AppData Data { get; private set; }

    /// <summary>Set when the data file could not be read and a fresh one was started.</summary>
    public string? LoadWarning { get; private set; }

    public DataStore(string filePath)
    {
        FilePath = Path.GetFullPath(filePath);
        Data = Load();
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LoanCalculator", "data.json");

    public UserAccount? FindUser(string username) =>
        Data.Users.FirstOrDefault(u => string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Data, JsonOptions));
        File.Move(temp, FilePath, overwrite: true);
    }

    private AppData Load()
    {
        AppData? data = null;
        if (File.Exists(FilePath))
        {
            try
            {
                data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(FilePath), JsonOptions);
            }
            catch (JsonException)
            {
                string backup = $"{FilePath}.corrupt-{DateTime.Now:yyyyMMddHHmmss}";
                File.Copy(FilePath, backup, overwrite: true);
                LoadWarning = $"Skedari i të dhënave ishte i dëmtuar dhe u ruajt si kopje: {backup}";
            }
        }

        data ??= new AppData();
        data.Users ??= new();
        data.ExchangeRates ??= new();

        if (string.IsNullOrEmpty(data.AdminPasswordHash))
        {
            data.AdminPasswordHash = PasswordHasher.Hash(DefaultAdminPassword);
            data.AdminUsingDefaultPassword = true;
        }

        foreach (var currency in Currencies.Supported)
        {
            if (!data.ExchangeRates.TryGetValue(currency.Code, out var rate) || rate <= 0)
                data.ExchangeRates[currency.Code] = currency.DefaultRate;
        }

        return data;
    }
}
