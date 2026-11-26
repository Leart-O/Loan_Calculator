using LoanCalculatorApp.Models;
using LoanCalculatorApp.Services;
using Spectre.Console;

namespace LoanCalculatorApp.UI;

public enum ResultOutcome { Back, Again, Deleted }

/// <summary>Loan input, result screen and the actions available on a result.</summary>
public sealed class Calculator(Ui ui, DataStore store)
{
    private const int MaxLoanNameLength = 40;

    public void Run(UserAccount? user, params string[] crumbs)
    {
        while (true)
        {
            var terms = AskTerms(crumbs, current: null);
            if (terms is null) return;
            if (ShowResult(LoanMath.Calculate(terms.Value), user, saved: null, crumbs) != ResultOutcome.Again) return;
        }
    }

    /// <summary>Asks for loan terms. With <paramref name="current"/>, empty input keeps the current value.</summary>
    public LoanTerms? AskTerms(string[] crumbs, LoanRecord? current)
    {
        ui.Header([.. crumbs, current is null ? "Kredi e re" : "Ndrysho kredinë"]);
        ui.Hint(current is null
            ? "Shkruani të dhënat e kredisë. Pranohen formate si [bold]15000[/], [bold]15 000[/] ose [bold]4,5[/].\n[grey]Lëreni fushën bosh dhe shtypni Enter për t'u kthyer.[/]"
            : "Shkruani vlerat e reja.\n[grey]Lëreni fushën bosh dhe shtypni Enter për të mbajtur vlerën aktuale.[/]");
        ui.Console.WriteLine();

        var amount = ui.AskDecimal("Shuma e kredisë (€)", LoanMath.MinAmount, LoanMath.MaxAmount, current?.Amount);
        if (amount is null) return null;
        var rate = ui.AskDecimal("Norma vjetore e interesit (%)", LoanMath.MinRate, LoanMath.MaxRate, current?.AnnualRate);
        if (rate is null) return null;
        var months = ui.AskDecimal("Periudha në muaj [grey](p.sh. 60 = 5 vjet)[/]", LoanMath.MinMonths, LoanMath.MaxMonths, current?.Months, wholeNumber: true);
        if (months is null) return null;

        return new LoanTerms(amount.Value, rate.Value, (int)months.Value);
    }

    public ResultOutcome ShowResult(LoanSummary summary, UserAccount? user, LoanRecord? saved, params string[] crumbs)
    {
        string? flash = user is null ? "[grey]Këshillë: krijoni një llogari për të ruajtur kreditë tuaja.[/]" : null;

        while (true)
        {
            ui.Header([.. crumbs, saved?.Name ?? "Rezultati"]);
            ui.Console.Write(LoanViews.Summary(summary, saved?.Name));
            if (flash is not null) ui.Console.MarkupLine(flash);
            flash = null;
            ui.Console.WriteLine();

            var items = new List<MenuItem<string>>
            {
                new("Plani vjetor i pagesave", "yearly"),
                new("Plani mujor i amortizimit", "monthly"),
                new("Konverto në valuta të tjera", "convert"),
            };
            if (user is not null && saved is null) items.Add(new("[rgb(74,222,128)]Ruaj në llogarinë time[/]", "save"));
            if (saved is not null)
            {
                items.Add(new("Ndrysho të dhënat e kredisë", "edit"));
                items.Add(new("Riemërto kredinë", "rename"));
                items.Add(new("[red]Fshi këtë kredi[/]", "delete"));
            }
            else
            {
                items.Add(new("Llogarit një kredi tjetër", "again"));
            }
            items.Add(new("[grey]← Kthehu[/]", "back"));

            switch (ui.Menu("Çfarë dëshironi të bëni?", items))
            {
                case "yearly":
                    ui.Header([.. crumbs, "Plani vjetor"]);
                    ui.Console.Write(LoanViews.YearlySchedule(summary));
                    ui.Pause();
                    break;

                case "monthly":
                    ui.Header([.. crumbs, "Plani mujor"]);
                    ui.Console.Write(LoanViews.MonthlySchedule(summary));
                    ui.Pause();
                    break;

                case "convert":
                    ui.Header([.. crumbs, "Valutat"]);
                    ui.Console.Write(LoanViews.Conversion(summary, store.Data.ExchangeRates));
                    ui.Pause();
                    break;

                case "save":
                    ui.Console.WriteLine();
                    string name = AskLoanName($"Kredia {user!.Loans.Count + 1}");
                    saved = new LoanRecord
                    {
                        Name = name,
                        Amount = summary.Terms.Amount,
                        AnnualRate = summary.Terms.AnnualRatePercent,
                        Months = summary.Terms.Months,
                        CreatedAt = DateTime.Now,
                    };
                    user.Loans.Add(saved);
                    store.Save();
                    flash = $"[green]✓[/] Kredia „{Markup.Escape(name)}” u ruajt në llogarinë tuaj.";
                    break;

                case "edit":
                    var terms = AskTerms(crumbs, saved);
                    if (terms is null) break;
                    saved!.Amount = terms.Value.Amount;
                    saved.AnnualRate = terms.Value.AnnualRatePercent;
                    saved.Months = terms.Value.Months;
                    store.Save();
                    summary = LoanMath.Calculate(terms.Value);
                    flash = "[green]✓[/] Të dhënat e kredisë u përditësuan.";
                    break;

                case "rename":
                    ui.Console.WriteLine();
                    saved!.Name = AskLoanName(saved.Name);
                    store.Save();
                    flash = "[green]✓[/] Kredia u riemërtua.";
                    break;

                case "delete":
                    ui.Console.WriteLine();
                    if (ui.Confirm($"Jeni të sigurt që doni të fshini „{Markup.Escape(saved!.Name)}”?"))
                    {
                        user?.Loans.Remove(saved);
                        store.Save();
                        return ResultOutcome.Deleted;
                    }
                    break;

                case "again":
                    return ResultOutcome.Again;

                default:
                    return ResultOutcome.Back;
            }
        }
    }

    private string AskLoanName(string defaultName) =>
        ui.AskText("Emri i kredisë",
            s => s.Length > MaxLoanNameLength ? $"Emri mund të ketë deri në {MaxLoanNameLength} karaktere." : null,
            defaultValue: defaultName)!;
}
