namespace app.Services;

/// <summary>Edad o diferencia entre dos fechas expresada en años, meses, días y segundos totales.</summary>
public readonly record struct AgeResult(int Years, int Months, int Days, long TotalSeconds);

/// <summary>Cálculo de la edad entre dos fechas y horas.</summary>
public static class AgeCalculator
{
    public static AgeResult Between(DateTime first, DateTime second)
    {
        DateTime earlier = first <= second ? first : second;
        DateTime later = first <= second ? second : first;

        int years = later.Year - earlier.Year;
        if (years > 0 && earlier.AddYears(years) > later)
            years--;
        if (years < 0)
            years = 0;

        DateTime cursor = earlier.AddYears(years);

        int months = (later.Year - cursor.Year) * 12 + later.Month - cursor.Month;
        if (months > 0 && cursor.AddMonths(months) > later)
            months--;
        if (months < 0)
            months = 0;

        cursor = cursor.AddMonths(months);

        int days = 0;
        while (cursor.AddDays(days + 1) <= later)
            days++;

        TimeSpan elapsed = later - earlier;
        long totalSeconds = elapsed.Ticks <= 0
            ? 0
            : (long)Math.Floor(elapsed.TotalSeconds);

        return new AgeResult(years, months, days, totalSeconds);
    }
}
