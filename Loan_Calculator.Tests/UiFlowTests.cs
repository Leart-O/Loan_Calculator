using LoanCalculatorApp.Services;
using LoanCalculatorApp.UI;
using Spectre.Console.Testing;

namespace Loan_Calculator.Tests;

/// <summary>Drives the real menus end-to-end with simulated key presses.</summary>
public class UiFlowTests : IDisposable
{
    // Home menu indexes
    private const int Login = 0, SignUp = 1, Guest = 2, Forgot = 3, Admin = 4, Exit = 5;

    private readonly string _dir = Directory.CreateTempSubdirectory("loancalc-ui-").FullName;
    private readonly TestConsole _console = new();

    public UiFlowTests()
    {
        _console.Profile.Capabilities.Interactive = true;
        _console.Profile.Width = 120;
    }

    private string DataFile => Path.Combine(_dir, "data.json");

    public void Dispose()
    {
        _console.Dispose();
        Directory.Delete(_dir, recursive: true);
    }

    private void Select(int index)
    {
        for (int i = 0; i < index; i++) _console.Input.PushKey(ConsoleKey.DownArrow);
        _console.Input.PushKey(ConsoleKey.Enter);
    }

    private void Type(params string[] lines)
    {
        foreach (var line in lines) _console.Input.PushTextWithEnter(line);
    }

    private void PressAnyKey() => _console.Input.PushKey(ConsoleKey.Enter);

    private void RunApp() => new App(_console, new DataStore(DataFile)).Run();

    [Fact]
    public void Sign_up_calculate_save_and_view_schedules()
    {
        Select(SignUp);
        Type("ana", "secret1", "secret1");
        Select(0);                      // security question
        Type("Tirana");
        Select(0);                      // dashboard: new loan
        Type("10000", "5", "60");
        Select(3);                      // result: save
        Type("");                       // accept default name
        Select(1); PressAnyKey();       // monthly schedule
        Select(2); PressAnyKey();       // currency conversion
        Select(0); PressAnyKey();       // yearly schedule
        Select(6);                      // back
        Select(1);                      // dashboard: my loans
        Select(1);                      // ← back
        Select(3);                      // logout
        Select(Exit);

        RunApp();

        string output = _console.Output;
        Assert.Contains("188,71 €", output);
        Assert.Contains("Kredia 1", output);
        Assert.Contains("USD", output);
        Assert.Contains("Plani mujor i amortizimit", output);
        Assert.Contains("Faleminderit", output);

        var user = new DataStore(DataFile).FindUser("ana");
        Assert.NotNull(user);
        var loan = Assert.Single(user!.Loans);
        Assert.Equal(10_000m, loan.Amount);
        Assert.Equal(5m, loan.AnnualRate);
        Assert.Equal(60, loan.Months);
    }

    [Fact]
    public void Guest_calculation_with_zero_interest_and_invalid_input()
    {
        Select(Guest);
        Type("abc", "12 000", "0", "12.5", "12");
        Select(0); PressAnyKey();       // yearly schedule
        Select(3);                      // calculate another
        Type("");                       // empty amount → back to home
        Select(Exit);

        RunApp();

        string output = _console.Output;
        Assert.Contains("Ju lutem shkruani një numër", output);
        Assert.Contains("numër të plotë", output);
        Assert.Contains("1 000,00 €", output);
        Assert.Contains("krijoni një llogari", output);
        Assert.Empty(new DataStore(DataFile).Data.Users);
    }

    [Fact]
    public void Failed_logins_then_recover_password_then_log_in()
    {
        var accounts = new AccountService(new DataStore(DataFile));
        accounts.Register("bob", "oldpass", "Q?", "Tirana");

        Select(Login);
        Type("bob", "wrong1", "bob", "wrong2", "bob", "wrong3");
        PressAnyKey();
        Select(Forgot);
        Type("bob", "Durres", "tirana", "newpass1", "newpass1");
        Select(Login);
        Type("bob", "newpass1");
        Select(2);                      // dashboard (no loans): logout
        Select(Exit);

        RunApp();

        string output = _console.Output;
        Assert.Contains("Shumë përpjekje të pasuksesshme", output);
        Assert.Contains("Përgjigjja nuk është e saktë", output);
        Assert.Contains("Fjalëkalimi u përditësua me sukses", output);
        Assert.Contains("Mirë se erdhët", output);
        Assert.NotNull(new AccountService(new DataStore(DataFile)).Authenticate("bob", "newpass1"));
    }

    [Fact]
    public void Admin_lists_updates_rates_and_deletes_users()
    {
        var store = new DataStore(DataFile);
        var bob = new AccountService(store).Register("bob", "secret1", "Q?", "a");
        bob.Loans.Add(new() { Name = "Shtëpia", Amount = 50_000m, AnnualRate = 4m, Months = 240 });
        store.Save();

        Select(Admin);
        Type("admin", "admin");
        Type("j");                      // don't change default password now
        // Admin menu: 0 list, 1 update, 2 delete, 3 rates, 4 password, 5 logout
        Select(0);                      // list users
        Select(0);                      //   bob
        Select(0);                      //     his loan
        Select(6);                      //     ← back from result
        Select(1);                      //   ← back from loans
        Select(1);                      // ← back from users
        Select(1);                      // update user
        Select(0);                      //   bob
        Select(2);                      //   loan data
        Select(0);                      //     the loan
        Type("60000", "", "");          //     new amount, keep rate & months
        Select(1);                      // update user
        Select(0);                      //   bob
        Select(0);                      //   rename
        Type("admin", "carl");          //   reserved name rejected, then carl
        Select(3);                      // exchange rates
        Select(0); Type("1,2");         //   USD
        Select(6);                      //   ← back
        Select(2);                      // delete user
        Select(0);                      //   carl
        Type("p");                      //   confirm
        Select(5);                      // logout
        Select(Exit);

        RunApp();

        string output = _console.Output;
        Assert.Contains("Hyrja si admin ishte e suksesshme", output);
        Assert.Contains("Shtëpia", output);
        Assert.Contains("Ky emër është i rezervuar", output);
        Assert.Contains("u riemërtua", output);
        Assert.Contains("u fshi me sukses", output);

        var reloaded = new DataStore(DataFile);
        Assert.Empty(reloaded.Data.Users);
        Assert.Equal(1.2m, reloaded.Data.ExchangeRates["USD"]);
    }

    [Fact]
    public void Admin_edit_loan_is_persisted()
    {
        var store = new DataStore(DataFile);
        var bob = new AccountService(store).Register("bob", "secret1", "Q?", "a");
        bob.Loans.Add(new() { Name = "Makina", Amount = 8_000m, AnnualRate = 6m, Months = 48 });
        store.Save();

        Select(Admin);
        Type("admin", "admin", "j");
        Select(1); Select(0); Select(2); Select(0);
        Type("9000", "5,5", "36");
        Select(5);
        Select(Exit);

        RunApp();

        var loan = new DataStore(DataFile).FindUser("bob")!.Loans.Single();
        Assert.Equal((9_000m, 5.5m, 36), (loan.Amount, loan.AnnualRate, loan.Months));
    }

    [Fact]
    public void Wrong_admin_password_three_times_is_refused()
    {
        Select(Admin);
        Type("admin", "x", "admin", "y", "root", "admin");
        PressAnyKey();
        Select(Exit);

        RunApp();

        Assert.Contains("Hyrja si admin dështoi", _console.Output);
        Assert.DoesNotContain("Hyrja si admin ishte e suksesshme", _console.Output);
    }
}
