using LoanCalculatorApp.Services;

namespace Loan_Calculator.Tests;

public class LoanMathTests
{
    [Fact]
    public void Standard_annuity_matches_known_value()
    {
        var s = LoanMath.Calculate(new LoanTerms(10_000m, 5m, 60));
        Assert.Equal(188.71m, s.MonthlyPayment);
        Assert.Equal(60, s.Schedule.Count);
        Assert.Equal(0m, s.Schedule[^1].Balance);
        Assert.Equal(10_000m, s.Schedule.Sum(r => r.Principal));
        Assert.Equal(s.TotalPaid, s.Terms.Amount + s.TotalInterest);
        Assert.InRange(s.TotalInterest, 1322m, 1324m);
    }

    [Fact]
    public void Zero_interest_splits_amount_evenly()
    {
        var s = LoanMath.Calculate(new LoanTerms(10_000m, 0m, 12));
        Assert.Equal(833.33m, s.MonthlyPayment);
        Assert.Equal(0m, s.TotalInterest);
        Assert.Equal(10_000m, s.TotalPaid);
        Assert.Equal(833.37m, s.Schedule[^1].Payment); // absorbs rounding
    }

    [Fact]
    public void Single_month_loan_repays_with_one_month_interest()
    {
        var s = LoanMath.Calculate(new LoanTerms(1_200m, 12m, 1));
        Assert.Equal(1_212m, s.MonthlyPayment);
        Assert.Single(s.Schedule);
    }

    [Fact]
    public void Extreme_terms_stay_finite()
    {
        var s = LoanMath.Calculate(new LoanTerms(LoanMath.MaxAmount, LoanMath.MaxRate, LoanMath.MaxMonths));
        Assert.Equal(0m, s.Schedule[^1].Balance);
        Assert.True(s.MonthlyPayment > 0);
    }

    [Theory]
    [InlineData(0, 5, 12)]
    [InlineData(1000, -1, 12)]
    [InlineData(1000, 101, 12)]
    [InlineData(1000, 5, 0)]
    [InlineData(1000, 5, 601)]
    public void Invalid_terms_are_rejected(decimal amount, decimal rate, int months)
    {
        Assert.NotNull(LoanMath.Validate(new LoanTerms(amount, rate, months)));
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanMath.MonthlyPayment(new LoanTerms(amount, rate, months)));
    }

    [Fact]
    public void Yearly_summary_groups_by_twelve_months()
    {
        var years = LoanMath.Calculate(new LoanTerms(5_000m, 4m, 30)).ByYear();
        Assert.Equal(3, years.Count);
        Assert.Equal(0m, years[^1].EndBalance);
        Assert.Equal(5_000m, years.Sum(y => y.Principal));
    }
}

public class FormatTests
{
    [Theory]
    [InlineData("15000", 15000)]
    [InlineData("15 000", 15000)]
    [InlineData("4,5", 4.5)]
    [InlineData("4.5", 4.5)]
    [InlineData("10.000,50", 10000.50)]
    [InlineData("10,000.50", 10000.50)]
    [InlineData("1.000.000", 1000000)]
    [InlineData("2 500 €", 2500)]
    [InlineData("3,25%", 3.25)]
    public void Parses_common_number_formats(string input, double expected)
    {
        Assert.True(Format.TryParseDecimal(input, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1,2,3.4.5")]
    public void Rejects_garbage(string input) => Assert.False(Format.TryParseDecimal(input, out _));

    [Fact]
    public void Formats_money_albanian_style() => Assert.Equal("12 345,60 €", Format.Money(12345.6m));

    [Theory]
    [InlineData(1, "1 muaj")]
    [InlineData(12, "1 vit")]
    [InlineData(60, "5 vjet")]
    [InlineData(18, "1 vit e 6 muaj")]
    public void Formats_duration(int months, string expected) => Assert.Equal(expected, Format.Duration(months));
}

public class AccountTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("loancalc-tests-").FullName;
    private string DataFile => Path.Combine(_dir, "data.json");

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Password_hash_verifies_and_is_salted()
    {
        string a = PasswordHasher.Hash("secret1"), b = PasswordHasher.Hash("secret1");
        Assert.NotEqual(a, b);
        Assert.True(PasswordHasher.Verify("secret1", a));
        Assert.False(PasswordHasher.Verify("secret2", a));
        Assert.False(PasswordHasher.Verify("secret1", "garbage"));
    }

    [Fact]
    public void Register_authenticate_and_persist()
    {
        var accounts = new AccountService(new DataStore(DataFile));
        accounts.Register("Ana", "secret1", "Q?", " Tirana ");

        var reloaded = new AccountService(new DataStore(DataFile));
        var user = reloaded.Authenticate("ana", "secret1"); // case-insensitive username
        Assert.NotNull(user);
        Assert.Null(reloaded.Authenticate("ana", "wrong"));
        Assert.True(reloaded.CheckSecurityAnswer(user!, "TIRANA"));
        Assert.DoesNotContain("secret1", File.ReadAllText(DataFile));
    }

    [Fact]
    public void Duplicate_and_invalid_usernames_are_rejected()
    {
        var accounts = new AccountService(new DataStore(DataFile));
        var ana = accounts.Register("ana", "secret1", "Q?", "a");
        var ben = accounts.Register("ben", "secret1", "Q?", "a");

        Assert.NotNull(accounts.ValidateNewUsername("ANA"));
        Assert.NotNull(accounts.ValidateNewUsername("admin"));
        Assert.NotNull(accounts.ValidateNewUsername(""));
        Assert.NotNull(accounts.ValidateNewUsername("a b"));
        Assert.Throws<InvalidOperationException>(() => accounts.Rename(ben, "ana"));
        accounts.Rename(ana, "Ana"); // renaming to own name with different casing is fine
        Assert.Equal(2, accounts.Store.Data.Users.Count);
    }

    [Fact]
    public void Default_admin_and_password_change()
    {
        var accounts = new AccountService(new DataStore(DataFile));
        Assert.True(accounts.AuthenticateAdmin("admin", "admin"));
        Assert.True(accounts.Store.Data.AdminUsingDefaultPassword);

        accounts.SetAdminPassword("n3wAdmin");
        var reloaded = new AccountService(new DataStore(DataFile));
        Assert.False(reloaded.AuthenticateAdmin("admin", "admin"));
        Assert.True(reloaded.AuthenticateAdmin("ADMIN", "n3wAdmin"));
        Assert.False(reloaded.Store.Data.AdminUsingDefaultPassword);
    }

    [Fact]
    public void Corrupt_data_file_is_backed_up_not_lost()
    {
        File.WriteAllText(DataFile, "{ not json");
        var store = new DataStore(DataFile);
        Assert.NotNull(store.LoadWarning);
        Assert.Empty(store.Data.Users);
        Assert.Single(Directory.GetFiles(_dir, "data.json.corrupt-*"));
    }
}
