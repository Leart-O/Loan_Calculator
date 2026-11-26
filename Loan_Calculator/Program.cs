using System.Text;
using LoanCalculatorApp.Services;
using LoanCalculatorApp.UI;
using Spectre.Console;

namespace LoanCalculatorApp;

internal static class Program
{
    /// <summary>
    /// Usage: Loan_Calculator [--data &lt;path-to-data.json&gt;]
    /// Data is saved to %APPDATA%\LoanCalculator\data.json by default.
    /// </summary>
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        string dataPath = DataStore.DefaultPath;
        int i = Array.IndexOf(args, "--data");
        if (i >= 0 && i + 1 < args.Length) dataPath = args[i + 1];

        var console = AnsiConsole.Console;
        if (!console.Profile.Capabilities.Interactive)
        {
            Console.Error.WriteLine("Ky aplikacion kërkon një terminal interaktiv. Hapeni drejtpërdrejt në Terminal ose Visual Studio.");
            return 1;
        }

        try
        {
            new App(console, new DataStore(dataPath)).Run();
            return 0;
        }
        catch (Exception ex)
        {
            console.WriteException(ex, ExceptionFormats.ShortenEverything);
            return 1;
        }
    }
}
