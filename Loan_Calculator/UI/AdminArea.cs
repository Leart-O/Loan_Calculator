using LoanCalculatorApp.Models;
using LoanCalculatorApp.Services;
using Spectre.Console;

namespace LoanCalculatorApp.UI;

/// <summary>Administrator login and panel.</summary>
public sealed class AdminArea(Ui ui, AccountService accounts, Calculator calculator)
{
    private const int MaxAttempts = 3;
    private static readonly string[] Root = ["Kryefaqja", "Administratori"];

    private DataStore Store => accounts.Store;

    public bool Login()
    {
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            ui.Header("Kryefaqja", "Hyrje si administrator");
            if (attempt == 1)
                ui.Hint("Hyni me kredencialet e administratorit.\n[grey]Lëreni emrin bosh dhe shtypni Enter për t'u kthyer.[/]");
            else
                ui.Error($"Hyrja dështoi. Përpjekja {attempt} nga {MaxAttempts}.");
            ui.Console.WriteLine();

            string? username = ui.AskText("Emri i administratorit:", allowEmpty: true);
            if (username is null) return false;
            string password = ui.AskSecret("Fjalëkalimi:");

            if (accounts.AuthenticateAdmin(username, password)) return true;
        }

        ui.Error("Shumë përpjekje të pasuksesshme. Hyrja si admin dështoi.");
        ui.Pause();
        return false;
    }

    public void Run()
    {
        string? flash = "[green]✓[/] Hyrja si admin ishte e suksesshme!";

        if (Store.Data.AdminUsingDefaultPassword)
        {
            ui.Header(Root);
            ui.Warning($"Po përdorni fjalëkalimin e paracaktuar „{DataStore.DefaultAdminPassword}”. Ju rekomandojmë ta ndryshoni.");
            ui.Console.WriteLine();
            if (ui.Confirm("Dëshironi ta ndryshoni tani?", defaultValue: true))
                flash = ChangeAdminPassword();
        }

        while (true)
        {
            ui.Header(Root);
            if (flash is not null) { ui.Console.MarkupLine(flash); ui.Console.WriteLine(); flash = null; }

            var users = Store.Data.Users;
            var loans = users.SelectMany(u => u.Loans).ToList();
            ui.Console.Write(LoanViews.StatCards(
                ("Përdorues", users.Count.ToString()),
                ("Kredi të ruajtura", loans.Count.ToString()),
                ("Vëllimi total", Format.Money(loans.Sum(l => l.Amount))),
                ("Norma mesatare", loans.Count == 0 ? "–" : Format.Percent(Math.Round(loans.Average(l => l.AnnualRate), 2)))));
            if (Store.Data.AdminUsingDefaultPassword)
                ui.Warning("Fjalëkalimi i administratorit është ende ai i paracaktuar.");
            ui.Console.WriteLine();

            switch (ui.Menu("Paneli i administratorit", new MenuItem<string>[]
            {
                new("Shfaq përdoruesit", "list"),
                new("Përditëso të dhënat e përdoruesit", "update"),
                new("[red]Fshi një përdorues[/]", "delete"),
                new("Kurset e këmbimit valutor", "rates"),
                new("Ndrysho fjalëkalimin e administratorit", "password"),
                new("[grey]← Dil si admin[/]", "logout"),
            }))
            {
                case "list": ListUsers(); break;
                case "update": flash = UpdateUser(); break;
                case "delete": flash = DeleteUser(); break;
                case "rates": ExchangeRates(); break;
                case "password": flash = ChangeAdminPassword(); break;
                default: return;
            }
        }
    }

    private void ListUsers()
    {
        while (true)
        {
            ui.Header([.. Root, "Përdoruesit"]);
            if (Store.Data.Users.Count == 0)
            {
                ui.Info("Nuk ka ende përdorues të regjistruar.");
                ui.Pause();
                return;
            }

            var table = new Table().Border(TableBorder.Rounded).BorderColor(Ui.Muted).Expand()
                .AddColumn("[bold]Përdoruesi[/]")
                .AddColumn(new TableColumn("[bold]Regjistruar[/]").RightAligned())
                .AddColumn(new TableColumn("[bold]Kredi[/]").Centered())
                .AddColumn(new TableColumn("[bold]Shuma totale[/]").RightAligned())
                .AddColumn(new TableColumn("[bold rgb(74,222,128)]Këste mujore[/]").RightAligned());
            foreach (var u in Store.Data.Users.OrderBy(u => u.Username, StringComparer.OrdinalIgnoreCase))
            {
                table.AddRow(
                    $"[bold]{Markup.Escape(u.Username)}[/]",
                    $"[grey]{u.CreatedAt:dd.MM.yyyy HH:mm}[/]",
                    u.Loans.Count.ToString(),
                    Format.Money(u.Loans.Sum(l => l.Amount)),
                    Format.Money(u.Loans.Sum(l => LoanMath.Calculate(LoanViews.ToTerms(l)).MonthlyPayment)));
            }
            ui.Console.Write(table);
            ui.Console.WriteLine();

            var user = SelectUser("Zgjidhni një përdorues për të parë kreditë");
            if (user is null) return;
            ShowUserLoans(user);
        }
    }

    private void ShowUserLoans(UserAccount user)
    {
        while (true)
        {
            string[] crumbs = [.. Root, user.Username];
            ui.Header(crumbs);
            if (user.Loans.Count == 0)
            {
                ui.Info($"{user.Username} nuk ka kredi të ruajtura.");
                ui.Pause();
                return;
            }
            ui.Console.Write(LoanViews.LoanList(user.Loans));
            ui.Console.WriteLine();

            var loan = SelectLoan(user, "Zgjidhni një kredi për detaje");
            if (loan is null) return;
            calculator.ShowResult(LoanMath.Calculate(LoanViews.ToTerms(loan)), user, loan, crumbs);
        }
    }

    private string? UpdateUser()
    {
        ui.Header([.. Root, "Përditëso"]);
        var user = SelectUser("Cilin përdorues dëshironi të përditësoni?");
        if (user is null) return null;

        while (true)
        {
            string[] crumbs = [.. Root, "Përditëso", user.Username];
            ui.Header(crumbs);
            ui.Console.MarkupLine($"Përdoruesi: [bold]{Markup.Escape(user.Username)}[/] [grey]· {user.Loans.Count} kredi[/]");
            ui.Console.WriteLine();

            switch (ui.Menu("Çfarë dëshironi të përditësoni?", new MenuItem<string>[]
            {
                new("Emrin e përdoruesit", "rename"),
                new("Rivendos fjalëkalimin", "password"),
                new("Të dhënat e kredisë (shuma / norma / koha)", "loan"),
                new("[grey]← Kthehu[/]", "back"),
            }))
            {
                case "rename":
                    string old = user.Username;
                    string? newName = ui.AskText("Emri i ri i përdoruesit:", s => accounts.ValidateNewUsername(s, except: user), allowEmpty: true);
                    if (newName is null) break;
                    accounts.Rename(user, newName);
                    return $"[green]✓[/] „{Markup.Escape(old)}” u riemërtua në „{Markup.Escape(user.Username)}”.";

                case "password":
                    accounts.SetPassword(user, ui.AskNewPassword());
                    return $"[green]✓[/] Fjalëkalimi i „{Markup.Escape(user.Username)}” u rivendos.";

                case "loan":
                    if (user.Loans.Count == 0)
                    {
                        ui.Info("Ky përdorues nuk ka kredi të ruajtura.");
                        ui.Pause();
                        break;
                    }
                    var loan = SelectLoan(user, "Cilën kredi dëshironi të ndryshoni?");
                    if (loan is null) break;
                    var terms = calculator.AskTerms(crumbs, loan);
                    if (terms is null) break;
                    loan.Amount = terms.Value.Amount;
                    loan.AnnualRate = terms.Value.AnnualRatePercent;
                    loan.Months = terms.Value.Months;
                    Store.Save();
                    return $"[green]✓[/] Kredia „{Markup.Escape(loan.Name)}” e „{Markup.Escape(user.Username)}” u përditësua.";

                default:
                    return null;
            }
        }
    }

    private string? DeleteUser()
    {
        ui.Header([.. Root, "Fshi përdorues"]);
        var user = SelectUser("Cilin përdorues dëshironi të fshini?");
        if (user is null) return null;

        ui.Console.WriteLine();
        if (!ui.Confirm($"Fshi „{Markup.Escape(user.Username)}” dhe {user.Loans.Count} kreditë e tij? Ky veprim nuk kthehet."))
            return "[grey]Fshirja u anulua.[/]";

        accounts.Delete(user);
        return $"[green]✓[/] Përdoruesi „{Markup.Escape(user.Username)}” u fshi me sukses.";
    }

    private void ExchangeRates()
    {
        while (true)
        {
            ui.Header([.. Root, "Kurset e këmbimit"]);
            var table = new Table().Border(TableBorder.Rounded).BorderColor(Ui.Muted)
                .AddColumn("[bold]Valuta[/]").AddColumn(new TableColumn("[bold]1 € =[/]").RightAligned());
            foreach (var c in Currencies.Supported)
                table.AddRow($"[bold]{c.Code}[/] [grey]{Markup.Escape(c.Name)}[/]", $"{Format.Number(Store.Data.ExchangeRates[c.Code], 4)} {c.Symbol}");
            ui.Console.Write(table);
            ui.Console.WriteLine();

            var items = Currencies.Supported
                .Select(c => new MenuItem<CurrencyInfo?>($"Ndrysho {c.Code}", c))
                .Append(new MenuItem<CurrencyInfo?>("Rikthe kurset e paracaktuara", new CurrencyInfo("*", "", "", 0)))
                .Append(new MenuItem<CurrencyInfo?>("[grey]← Kthehu[/]", null));
            var choice = ui.Menu("Zgjidhni valutën", items);
            if (choice is null) return;

            if (choice.Code == "*")
            {
                if (ui.Confirm("Të rikthehen të gjitha kurset e paracaktuara?"))
                {
                    Store.Data.ExchangeRates = Currencies.DefaultRates();
                    Store.Save();
                }
                continue;
            }

            var rate = ui.AskDecimal($"Kursi i ri për 1 € në {choice.Code}", 0.0001m, 1_000_000m, Store.Data.ExchangeRates[choice.Code]);
            if (rate is null) continue;
            Store.Data.ExchangeRates[choice.Code] = rate.Value;
            Store.Save();
        }
    }

    private string ChangeAdminPassword()
    {
        ui.Header([.. Root, "Fjalëkalimi"]);
        accounts.SetAdminPassword(ui.AskNewPassword("Fjalëkalimi i ri i administratorit"));
        return "[green]✓[/] Fjalëkalimi i administratorit u ndryshua.";
    }

    private UserAccount? SelectUser(string title)
    {
        var users = Store.Data.Users.OrderBy(u => u.Username, StringComparer.OrdinalIgnoreCase).ToList();
        if (users.Count == 0)
        {
            ui.Info("Nuk ka ende përdorues të regjistruar.");
            ui.Pause();
            return null;
        }
        var items = users
            .Select(u => new MenuItem<UserAccount?>($"{Markup.Escape(u.Username)} [grey]· {u.Loans.Count} kredi[/]", u))
            .Append(new MenuItem<UserAccount?>("[grey]← Kthehu[/]", null));
        return ui.Menu(title, items);
    }

    private LoanRecord? SelectLoan(UserAccount user, string title)
    {
        var items = user.Loans
            .Select((l, i) => new MenuItem<LoanRecord?>(
                $"{i + 1}. {Markup.Escape(l.Name)} [grey]· {Format.Money(l.Amount)} · {Format.Percent(l.AnnualRate)} · {l.Months} muaj[/]", l))
            .Append(new MenuItem<LoanRecord?>("[grey]← Kthehu[/]", null));
        return ui.Menu(title, items);
    }
}
