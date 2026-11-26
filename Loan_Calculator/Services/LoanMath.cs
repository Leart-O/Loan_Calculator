namespace LoanCalculatorApp.Services;

public readonly record struct LoanTerms(decimal Amount, decimal AnnualRatePercent, int Months);

public sealed record AmortizationRow(int Month, decimal Payment, decimal Principal, decimal Interest, decimal Balance);

public sealed record YearSummary(int Year, decimal Paid, decimal Principal, decimal Interest, decimal EndBalance);

public sealed record LoanSummary(
    LoanTerms Terms,
    decimal MonthlyPayment,
    decimal TotalPaid,
    decimal TotalInterest,
    IReadOnlyList<AmortizationRow> Schedule)
{
    public decimal MonthlyRatePercent => Terms.AnnualRatePercent / 12m;

    public IReadOnlyList<YearSummary> ByYear() => Schedule
        .GroupBy(r => (r.Month - 1) / 12 + 1)
        .Select(g => new YearSummary(
            g.Key,
            g.Sum(r => r.Payment),
            g.Sum(r => r.Principal),
            g.Sum(r => r.Interest),
            g.Last().Balance))
        .ToList();
}

/// <summary>Annuity (equal monthly installment) loan maths, done in decimal to avoid rounding drift.</summary>
public static class LoanMath
{
    public const decimal MinAmount = 1m;
    public const decimal MaxAmount = 100_000_000m;
    public const decimal MinRate = 0m;
    public const decimal MaxRate = 100m;
    public const int MinMonths = 1;
    public const int MaxMonths = 600;

    public static string? Validate(LoanTerms t)
    {
        if (t.Amount < MinAmount || t.Amount > MaxAmount) return $"Shuma duhet të jetë nga {MinAmount} deri në {MaxAmount:N0}.";
        if (t.AnnualRatePercent < MinRate || t.AnnualRatePercent > MaxRate) return $"Norma duhet të jetë nga {MinRate} deri në {MaxRate}%.";
        if (t.Months < MinMonths || t.Months > MaxMonths) return $"Periudha duhet të jetë nga {MinMonths} deri në {MaxMonths} muaj.";
        return null;
    }

    /// <summary>Exact (unrounded) monthly installment.</summary>
    public static decimal MonthlyPayment(LoanTerms t)
    {
        var error = Validate(t);
        if (error is not null) throw new ArgumentOutOfRangeException(nameof(t), error);

        if (t.AnnualRatePercent == 0m) return t.Amount / t.Months;

        decimal r = t.AnnualRatePercent / 100m / 12m;
        // A·r / (1 − (1+r)^−n): the discount factor shrinks towards 0, so it cannot overflow.
        decimal discount = Pow(1m / (1m + r), t.Months);
        return t.Amount * r / (1m - discount);
    }

    public static LoanSummary Calculate(LoanTerms t)
    {
        decimal payment = Round(MonthlyPayment(t));
        decimal r = t.AnnualRatePercent / 100m / 12m;
        decimal balance = t.Amount;
        var rows = new List<AmortizationRow>(t.Months);

        for (int month = 1; month <= t.Months && balance > 0m; month++)
        {
            decimal interest = Round(balance * r);
            decimal principal = payment - interest;
            if (month == t.Months || principal > balance)
                principal = balance; // last installment absorbs rounding differences

            balance -= principal;
            rows.Add(new AmortizationRow(month, principal + interest, principal, interest, balance));
        }

        return new LoanSummary(t, payment, rows.Sum(x => x.Payment), rows.Sum(x => x.Interest), rows);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal Pow(decimal x, int n)
    {
        decimal result = 1m;
        while (n > 0)
        {
            if ((n & 1) == 1) result *= x;
            x *= x;
            n >>= 1;
        }
        return result;
    }
}
