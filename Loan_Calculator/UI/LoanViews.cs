using LoanCalculatorApp.Models;
using LoanCalculatorApp.Services;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace LoanCalculatorApp.UI;

/// <summary>Renderables for loan results.</summary>
public static class LoanViews
{
    public static IRenderable Summary(LoanSummary s, string? title = null)
    {
        var t = s.Terms;

        var hero = new Rows(
            new Markup("[grey]Kësti mujor[/]"),
            new Markup($"[bold rgb(74,222,128)]{Format.Money(s.MonthlyPayment)}[/]"),
            new Markup($"[grey]× {t.Months} muaj[/]"));

        var details = new Table().Border(TableBorder.None).HideHeaders()
            .AddColumn(new TableColumn("").PadRight(3))
            .AddColumn(new TableColumn("").RightAligned());
        details.AddRow("[grey]Shuma e kredisë[/]", $"[bold]{Format.Money(t.Amount)}[/]");
        details.AddRow("[grey]Norma vjetore e interesit[/]", Format.Percent(t.AnnualRatePercent));
        details.AddRow("[grey]Norma mujore e interesit[/]", Format.Percent(Math.Round(s.MonthlyRatePercent, 4)));
        details.AddRow("[grey]Periudha[/]", $"{t.Months} muaj [grey]({Format.Duration(t.Months)})[/]");
        details.AddRow("[grey]Interesi total[/]", $"[rgb(251,146,60)]{Format.Money(s.TotalInterest)}[/]");
        details.AddRow("[grey]Totali për t'u paguar[/]", $"[bold]{Format.Money(s.TotalPaid)}[/]");

        var top = new Grid().AddColumn(new GridColumn().PadRight(6)).AddColumn();
        top.AddRow(new Padder(hero, new Padding(1, 1, 1, 0)), details);

        IRenderable body = top;
        if (s.TotalPaid > 0)
        {
            double principalShare = (double)(t.Amount / s.TotalPaid * 100m);
            var chart = new BreakdownChart().FullSize()
                .UseValueFormatter((v, _) => $"{v:0.0}%".Replace('.', ','))
                .AddItem($"Kryegjëja {Format.Money(t.Amount)}", principalShare, Ui.Principal)
                .AddItem($"Interesi {Format.Money(s.TotalInterest)}", 100 - principalShare, Ui.Interest);
            body = new Rows(top, new Text(""), new Markup("[grey]Struktura e pagesës totale[/]"), chart);
        }

        return new Panel(body)
            .Header(title is null ? " Rezultati " : $" {Markup.Escape(title)} ")
            .Border(BoxBorder.Rounded).BorderColor(Ui.Accent).Padding(2, 1).Expand();
    }

    public static IRenderable YearlySchedule(LoanSummary s)
    {
        var years = s.ByYear();
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Ui.Muted).Expand()
            .Title("[bold]Plani vjetor i pagesave[/]")
            .AddColumn(new TableColumn("[bold]Viti[/]").Centered())
            .AddColumn(new TableColumn("[bold]Paguar[/]").RightAligned())
            .AddColumn(new TableColumn("[bold rgb(74,222,128)]Kryegjëja[/]").RightAligned())
            .AddColumn(new TableColumn("[bold rgb(251,146,60)]Interesi[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Bilanci në fund[/]").RightAligned());

        foreach (var y in years)
            table.AddRow(y.Year.ToString(), Format.Money(y.Paid), Format.Money(y.Principal), Format.Money(y.Interest), Format.Money(y.EndBalance));

        table.AddEmptyRow();
        table.AddRow("[bold]Totali[/]", $"[bold]{Format.Money(s.TotalPaid)}[/]", $"[bold]{Format.Money(s.Terms.Amount)}[/]",
            $"[bold]{Format.Money(s.TotalInterest)}[/]", "");

        var chart = new BarChart().Label("[grey]Bilanci i mbetur në fund të çdo viti (€)[/]").LeftAlignLabel().Width(70);
        foreach (var y in years.Take(30))
            chart.AddItem($"Viti {y.Year}", (double)Math.Round(y.EndBalance, 0), Ui.Accent);

        return new Rows(table, new Text(""), chart);
    }

    public static IRenderable MonthlySchedule(LoanSummary s)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Ui.Muted).Expand()
            .Title("[bold]Plani mujor i amortizimit[/]")
            .AddColumn(new TableColumn("[bold]Muaji[/]").Centered())
            .AddColumn(new TableColumn("[bold]Kësti[/]").RightAligned())
            .AddColumn(new TableColumn("[bold rgb(74,222,128)]Kryegjëja[/]").RightAligned())
            .AddColumn(new TableColumn("[bold rgb(251,146,60)]Interesi[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Bilanci[/]").RightAligned());

        foreach (var r in s.Schedule)
        {
            string month = r.Month % 12 == 0 ? $"[bold]{r.Month}[/]" : r.Month.ToString();
            table.AddRow(month, Format.Money(r.Payment), Format.Money(r.Principal), Format.Money(r.Interest), Format.Money(r.Balance));
        }

        table.AddEmptyRow();
        table.AddRow("[bold]Totali[/]", $"[bold]{Format.Money(s.TotalPaid)}[/]", $"[bold]{Format.Money(s.Terms.Amount)}[/]",
            $"[bold]{Format.Money(s.TotalInterest)}[/]", "");
        return table;
    }

    public static IRenderable Conversion(LoanSummary s, IReadOnlyDictionary<string, decimal> rates)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Ui.Muted).Expand()
            .Title("[bold]Kredia në valuta të tjera[/]")
            .Caption("[grey]Kurse indikative – administratori mund t'i përditësojë.[/]")
            .AddColumn("[bold]Valuta[/]")
            .AddColumn(new TableColumn("[bold]Kursi (1 €)[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Shuma e kredisë[/]").RightAligned())
            .AddColumn(new TableColumn("[bold rgb(74,222,128)]Kësti mujor[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Totali për t'u paguar[/]").RightAligned());

        table.AddRow("[bold]EUR[/] [grey]Euro[/]", "1,0000", Format.Money(s.Terms.Amount), $"[bold]{Format.Money(s.MonthlyPayment)}[/]", Format.Money(s.TotalPaid));
        foreach (var c in Currencies.Supported)
        {
            decimal rate = rates.TryGetValue(c.Code, out var r) ? r : c.DefaultRate;
            table.AddRow($"[bold]{c.Code}[/] [grey]{Markup.Escape(c.Name)}[/]", Format.Number(rate, 4),
                Format.Money(s.Terms.Amount * rate, c.Symbol),
                $"[bold]{Format.Money(s.MonthlyPayment * rate, c.Symbol)}[/]",
                Format.Money(s.TotalPaid * rate, c.Symbol));
        }
        return table;
    }

    public static Table LoanList(IEnumerable<LoanRecord> loans, bool withIndex = true)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Ui.Muted).Expand();
        if (withIndex) table.AddColumn(new TableColumn("[bold]#[/]").Centered());
        table.AddColumn("[bold]Emri[/]")
            .AddColumn(new TableColumn("[bold]Shuma[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Norma[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Periudha[/]").RightAligned())
            .AddColumn(new TableColumn("[bold rgb(74,222,128)]Kësti mujor[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Krijuar[/]").RightAligned());

        int i = 1;
        foreach (var loan in loans)
        {
            var s = LoanMath.Calculate(ToTerms(loan));
            var cells = new List<string>();
            if (withIndex) cells.Add((i++).ToString());
            cells.AddRange([
                Markup.Escape(loan.Name), Format.Money(loan.Amount), Format.Percent(loan.AnnualRate),
                $"{loan.Months} muaj", $"[bold]{Format.Money(s.MonthlyPayment)}[/]", $"[grey]{loan.CreatedAt:dd.MM.yyyy}[/]",
            ]);
            table.AddRow(cells.ToArray());
        }
        return table;
    }

    public static IRenderable StatCards(params (string Label, string Value)[] stats)
    {
        var cards = stats.Select(s => (IRenderable)new Panel(new Rows(
                new Markup($"[grey]{s.Label}[/]"),
                new Markup($"[bold]{s.Value}[/]")))
            .Border(BoxBorder.Rounded).BorderColor(Ui.Muted).Padding(2, 0).Expand());
        return new Columns(cards).Expand();
    }

    public static LoanTerms ToTerms(LoanRecord loan) => new(loan.Amount, loan.AnnualRate, loan.Months);
}
