using LoanCalculatorApp.Models;
using LoanCalculatorApp.Services;
using Spectre.Console;

namespace LoanCalculatorApp.UI;

/// <summary>Dashboard for a logged-in user.</summary>
public sealed class UserArea(Ui ui, AccountService accounts, Calculator calculator)
{
    public void Run(UserAccount user)
    {
        string? flash = $"[green]✓[/] Hyrja ishte e suksesshme. Mirë se erdhët, [bold]{Markup.Escape(user.Username)}[/]!";

        while (true)
        {
            string[] crumbs = ["Kryefaqja", user.Username];
            ui.Header(crumbs);
            if (flash is not null) { ui.Console.MarkupLine(flash); ui.Console.WriteLine(); flash = null; }

            var summaries = user.Loans.Select(l => LoanMath.Calculate(LoanViews.ToTerms(l))).ToList();
            ui.Console.Write(LoanViews.StatCards(
                ("Kredi të ruajtura", user.Loans.Count.ToString()),
                ("Shuma totale e kredive", Format.Money(user.Loans.Sum(l => l.Amount))),
                ("Këste mujore gjithsej", Format.Money(summaries.Sum(s => s.MonthlyPayment)))));
            ui.Console.WriteLine();

            if (user.Loans.Count > 0)
            {
                ui.Console.Write(new Rule("[grey]Kreditë e fundit[/]").LeftJustified().RuleStyle(new Style(Ui.Muted)));
                ui.Console.Write(LoanViews.LoanList(user.Loans.OrderByDescending(l => l.CreatedAt).Take(5), withIndex: false));
            }
            else
            {
                ui.Hint("Nuk keni ende kredi të ruajtura.\nZgjidhni [bold]Llogarit kredi të re[/], pastaj [bold]Ruaj në llogarinë time[/].");
            }
            ui.Console.WriteLine();

            var items = new List<MenuItem<string>> { new("Llogarit kredi të re", "new") };
            if (user.Loans.Count > 0) items.Add(new($"Kreditë e mia [grey]({user.Loans.Count})[/]", "loans"));
            items.Add(new("Ndrysho fjalëkalimin", "password"));
            items.Add(new("[grey]← Dil nga llogaria[/]", "logout"));

            switch (ui.Menu("Menuja", items))
            {
                case "new":
                    calculator.Run(user, crumbs);
                    break;
                case "loans":
                    MyLoans(user, crumbs);
                    break;
                case "password":
                    flash = ChangePassword(user, crumbs);
                    break;
                default:
                    return;
            }
        }
    }

    private void MyLoans(UserAccount user, string[] crumbs)
    {
        while (user.Loans.Count > 0)
        {
            ui.Header([.. crumbs, "Kreditë e mia"]);
            ui.Console.Write(LoanViews.LoanList(user.Loans));
            ui.Console.WriteLine();

            var items = user.Loans
                .Select((l, i) => new MenuItem<LoanRecord?>(
                    $"{i + 1}. {Markup.Escape(l.Name)} [grey]· {Format.Money(l.Amount)} · {Format.Percent(l.AnnualRate)} · {l.Months} muaj[/]", l))
                .Append(new MenuItem<LoanRecord?>("[grey]← Kthehu[/]", null));

            var loan = ui.Menu("Zgjidhni një kredi për ta hapur", items);
            if (loan is null) return;
            calculator.ShowResult(LoanMath.Calculate(LoanViews.ToTerms(loan)), user, loan, [.. crumbs, "Kreditë e mia"]);
        }
    }

    private string? ChangePassword(UserAccount user, string[] crumbs)
    {
        ui.Header([.. crumbs, "Ndrysho fjalëkalimin"]);
        string current = ui.AskSecret("Fjalëkalimi aktual:");
        if (accounts.Authenticate(user.Username, current) is null)
        {
            ui.Error("Fjalëkalimi aktual nuk është i saktë.");
            ui.Pause();
            return null;
        }
        accounts.SetPassword(user, ui.AskNewPassword());
        return "[green]✓[/] Fjalëkalimi u ndryshua me sukses.";
    }
}
