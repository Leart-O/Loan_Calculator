using LoanCalculatorApp.Services;
using Spectre.Console;

namespace LoanCalculatorApp.UI;

/// <summary>Home screen plus sign-up, log-in and password recovery.</summary>
public sealed class App
{
    private const int MaxAttempts = 3;

    private readonly Ui _ui;
    private readonly DataStore _store;
    private readonly AccountService _accounts;
    private readonly Calculator _calculator;
    private readonly UserArea _userArea;
    private readonly AdminArea _adminArea;

    public App(IAnsiConsole console, DataStore store)
    {
        _ui = new Ui(console);
        _store = store;
        _accounts = new AccountService(store);
        _calculator = new Calculator(_ui, store);
        _userArea = new UserArea(_ui, _accounts, _calculator);
        _adminArea = new AdminArea(_ui, _accounts, _calculator);
    }

    public void Run()
    {
        string? flash = _store.LoadWarning is null ? null : $"[yellow]![/] {Markup.Escape(_store.LoadWarning)}";

        while (true)
        {
            _ui.Banner();
            if (flash is not null) { _ui.Console.MarkupLine(flash); _ui.Console.WriteLine(); flash = null; }

            switch (_ui.Menu("Mirë se vini! Zgjidhni një opsion:", new MenuItem<string>[]
            {
                new("Hyr në llogari", "login"),
                new("Krijo llogari të re", "signup"),
                new("Llogaritje e shpejtë [grey](pa llogari)[/]", "guest"),
                new("Harrova fjalëkalimin", "forgot"),
                new("Paneli i administratorit", "admin"),
                new("[grey]Dil nga aplikacioni[/]", "exit"),
            }))
            {
                case "login": LogIn(); break;
                case "signup": SignUp(); break;
                case "guest": _calculator.Run(null, "Kryefaqja", "Llogaritje e shpejtë"); break;
                case "forgot": flash = ForgotPassword(); break;
                case "admin":
                    if (_adminArea.Login()) _adminArea.Run();
                    break;
                default:
                    _ui.Console.Clear();
                    _ui.Console.MarkupLine($"[bold rgb(56,189,176)]◆[/] Faleminderit që përdorët [bold]{Ui.AppName}[/]!");
                    return;
            }
        }
    }

    private void LogIn()
    {
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            _ui.Header("Kryefaqja", "Hyrje");
            if (attempt == 1)
                _ui.Hint("Hyni në llogarinë tuaj.\n[grey]Lëreni emrin bosh dhe shtypni Enter për t'u kthyer.[/]");
            else
                _ui.Error($"Emri i përdoruesit ose fjalëkalimi nuk është i saktë. Përpjekja {attempt} nga {MaxAttempts}.");
            _ui.Console.WriteLine();

            string? username = _ui.AskText("Emri i përdoruesit:", allowEmpty: true);
            if (username is null) return;
            string password = _ui.AskSecret("Fjalëkalimi:");

            var user = _accounts.Authenticate(username, password);
            if (user is not null)
            {
                _userArea.Run(user);
                return;
            }
        }

        _ui.Error("Shumë përpjekje të pasuksesshme.");
        _ui.Info("Nëse e keni harruar fjalëkalimin, zgjidhni „Harrova fjalëkalimin” në kryefaqe.");
        _ui.Pause();
    }

    private void SignUp()
    {
        _ui.Header("Kryefaqja", "Llogari e re");
        _ui.Hint("Krijoni një llogari për të ruajtur dhe menaxhuar kreditë tuaja.\n[grey]Lëreni emrin bosh dhe shtypni Enter për t'u kthyer.[/]");
        _ui.Console.WriteLine();

        string? username = _ui.AskText("Emri i përdoruesit [grey](3–20 karaktere)[/]:", s => _accounts.ValidateNewUsername(s), allowEmpty: true);
        if (username is null) return;
        string password = _ui.AskNewPassword("Fjalëkalimi");

        _ui.Console.WriteLine();
        _ui.Info("Pyetja e sigurisë përdoret nëse harroni fjalëkalimin.");
        string question = _ui.Menu("Zgjidhni një pyetje sigurie:",
            AccountService.SecurityQuestions.Select(q => new MenuItem<string>(Markup.Escape(q), q)));
        _ui.Console.MarkupLine($"[bold]Pyetja:[/] {Markup.Escape(question)}");
        string answer = _ui.AskText("Përgjigjja:")!;

        var user = _accounts.Register(username, password, question, answer);
        _userArea.Run(user);
    }

    private string? ForgotPassword()
    {
        _ui.Header("Kryefaqja", "Rikuperimi i fjalëkalimit");
        _ui.Hint("Shkruani emrin e përdoruesit dhe përgjigjuni pyetjes së sigurisë.\n[grey]Lëreni emrin bosh dhe shtypni Enter për t'u kthyer.[/]");
        _ui.Console.WriteLine();

        string? username = _ui.AskText("Emri i përdoruesit:", allowEmpty: true);
        if (username is null) return null;

        var user = _store.FindUser(username);
        if (user is null)
        {
            _ui.Error("Përdoruesi nuk u gjet.");
            _ui.Pause();
            return null;
        }

        _ui.Console.MarkupLine($"[bold]Pyetja e sigurisë:[/] {Markup.Escape(user.SecurityQuestion)}");
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            string answer = _ui.AskText("Përgjigjja:")!;
            if (_accounts.CheckSecurityAnswer(user, answer))
            {
                _ui.Success("Përgjigjja është e saktë.");
                _accounts.SetPassword(user, _ui.AskNewPassword());
                return "[green]✓[/] Fjalëkalimi u përditësua me sukses. Tani mund të hyni në llogari.";
            }
            _ui.Error(attempt < MaxAttempts ? "Përgjigjja nuk është e saktë. Provoni përsëri." : "Përgjigjja nuk është e saktë.");
        }

        _ui.Pause();
        return null;
    }
}
