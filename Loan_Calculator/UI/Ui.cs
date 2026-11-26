using LoanCalculatorApp.Services;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace LoanCalculatorApp.UI;

public sealed record MenuItem<T>(string Label, T Value);

/// <summary>Shared look &amp; feel: colours, header, messages and validated prompts.</summary>
public sealed class Ui(IAnsiConsole console)
{
    public static readonly Color Accent = new(56, 189, 176);   // teal
    public static readonly Color Principal = new(74, 222, 128); // green
    public static readonly Color Interest = new(251, 146, 60);  // orange
    public static readonly Color Muted = Color.Grey;

    public const string AppName = "Kalkulatori i Kredisë";
    public const string AppVersion = "2.0";

    public IAnsiConsole Console => console;

    public void Header(params string[] breadcrumb)
    {
        console.Clear();
        var title = new Markup($"[bold rgb(56,189,176)]◆ {AppName}[/] [grey]v{AppVersion}[/]");
        IRenderable crumbs = breadcrumb.Length == 0
            ? new Text("")
            : new Markup("[grey]" + string.Join(" [rgb(56,189,176)]›[/] ", breadcrumb.Select(Markup.Escape)) + "[/]");

        var grid = new Grid().AddColumn(new GridColumn().NoWrap()).AddColumn(new GridColumn().RightAligned());
        grid.AddRow(title, crumbs);
        console.Write(new Panel(grid).Border(BoxBorder.Rounded).BorderColor(Accent).Expand());
        console.WriteLine();
    }

    public void Banner()
    {
        console.Clear();
        if (console.Profile.Width >= 60)
            console.Write(new FigletText("KREDI").Color(Accent).Centered());
        console.Write(new Markup($"[bold]{AppName}[/] [grey]· v{AppVersion}[/]").Centered());
        console.WriteLine();
        console.Write(new Markup("[grey]Llogaritni këstin mujor, planin e pagesave dhe koston reale të kredisë[/]").Centered());
        console.WriteLine();
        console.WriteLine();
        console.Write(new Rule().RuleStyle(new Style(Muted)));
        console.WriteLine();
    }

    public void Success(string message) => console.MarkupLine($"[green]✓[/] {Markup.Escape(message)}");
    public void Error(string message) => console.MarkupLine($"[red]✗[/] {Markup.Escape(message)}");
    public void Warning(string message) => console.MarkupLine($"[yellow]![/] {Markup.Escape(message)}");
    public void Info(string message) => console.MarkupLine($"[grey]{Markup.Escape(message)}[/]");

    public void Hint(string markup) =>
        console.Write(new Panel(new Markup(markup)).Border(BoxBorder.Rounded).BorderColor(Muted).Padding(1, 0));

    public void Pause()
    {
        console.WriteLine();
        console.Markup("[grey]Shtypni çdo tast për të vazhduar…[/]");
        console.Input.ReadKey(intercept: true);
        console.WriteLine();
    }

    public T Menu<T>(string title, IEnumerable<MenuItem<T>> items)
    {
        var prompt = new SelectionPrompt<MenuItem<T>>()
            .Title($"[bold]{title}[/]")
            .PageSize(12)
            .HighlightStyle(new Style(Color.Black, Accent, Decoration.Bold))
            .MoreChoicesText("[grey](lëvizni lart/poshtë për më shumë)[/]")
            .UseConverter(i => i.Label)
            .AddChoices(items);
        prompt.WrapAround = true;
        return console.Prompt(prompt).Value;
    }

    public bool Confirm(string question, bool defaultValue = false) =>
        console.Prompt(new ConfirmationPrompt($"[bold]{question}[/]")
        {
            DefaultValue = defaultValue,
            Yes = 'p',
            No = 'j',
            InvalidChoiceMessage = "[red]Shtypni 'p' (po) ose 'j' (jo).[/]",
        });

    /// <summary>Asks for free text. Empty input returns <c>null</c> when <paramref name="allowEmpty"/>.</summary>
    public string? AskText(string label, Func<string, string?>? validate = null, bool allowEmpty = false, string? defaultValue = null)
    {
        var prompt = new TextPrompt<string>($"[bold]{label}[/]")
            .PromptStyle(new Style(Accent))
            .Validate(s =>
            {
                if (string.IsNullOrWhiteSpace(s))
                    return allowEmpty || defaultValue is not null ? ValidationResult.Success() : ValidationResult.Error("[red]Kjo fushë nuk mund të jetë bosh.[/]");
                var error = validate?.Invoke(s.Trim());
                return error is null ? ValidationResult.Success() : ValidationResult.Error($"[red]{Markup.Escape(error)}[/]");
            });
        if (allowEmpty || defaultValue is not null) prompt.AllowEmpty();
        if (defaultValue is not null)
        {
            prompt.DefaultValue(defaultValue);
            prompt.DefaultValueStyle(new Style(Muted));
        }

        string result = console.Prompt(prompt).Trim();
        return result.Length == 0 ? defaultValue : result;
    }

    public string AskSecret(string label, Func<string, string?>? validate = null)
    {
        var prompt = new TextPrompt<string>($"[bold]{label}[/]")
            .PromptStyle(new Style(Accent))
            .Secret('•')
            .Validate(s =>
            {
                if (string.IsNullOrEmpty(s)) return ValidationResult.Error("[red]Kjo fushë nuk mund të jetë bosh.[/]");
                var error = validate?.Invoke(s);
                return error is null ? ValidationResult.Success() : ValidationResult.Error($"[red]{Markup.Escape(error)}[/]");
            });
        return console.Prompt(prompt);
    }

    /// <summary>Asks for a new password twice until both entries match.</summary>
    public string AskNewPassword(string label = "Fjalëkalimi i ri")
    {
        while (true)
        {
            string first = AskSecret($"{label} [grey](min. {AccountService.MinPasswordLength} karaktere)[/]:", AccountService.ValidatePassword);
            string second = AskSecret("Përsëritni fjalëkalimin:");
            if (first == second) return first;
            Error("Fjalëkalimet nuk përputhen. Provoni përsëri.");
        }
    }

    /// <summary>
    /// Asks for a number. Empty input returns <paramref name="current"/> (edit mode) or <c>null</c> (cancel).
    /// </summary>
    public decimal? AskDecimal(string label, decimal min, decimal max, decimal? current = null, bool wholeNumber = false)
    {
        string suffix = current is null ? "" : $" [grey](aktuale: {Format.Number(current.Value, wholeNumber ? 0 : 2)})[/]";
        var prompt = new TextPrompt<string>($"[bold]{label}[/]{suffix}:")
            .PromptStyle(new Style(Accent))
            .AllowEmpty()
            .Validate(s =>
            {
                if (string.IsNullOrWhiteSpace(s)) return ValidationResult.Success();
                if (!Format.TryParseDecimal(s, out var v))
                    return ValidationResult.Error("[red]Ju lutem shkruani një numër (p.sh. 15000 ose 4,5).[/]");
                if (wholeNumber && v != decimal.Truncate(v))
                    return ValidationResult.Error("[red]Ju lutem shkruani një numër të plotë.[/]");
                if (v < min || v > max)
                    return ValidationResult.Error($"[red]Vlera duhet të jetë nga {Format.Number(min, wholeNumber ? 0 : 2)} deri në {Format.Number(max, wholeNumber ? 0 : 2)}.[/]");
                return ValidationResult.Success();
            });

        string input = console.Prompt(prompt);
        if (string.IsNullOrWhiteSpace(input)) return current;
        Format.TryParseDecimal(input, out var value);
        return value;
    }
}
