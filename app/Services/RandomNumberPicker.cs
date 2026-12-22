using System.Globalization;

namespace app.Services;

/// <summary>
/// Selección de números enteros aleatorios dentro de un rango inclusivo, con o
/// sin repetición. El rango usa <see cref="long"/> para admitir valores
/// negativos y extremos sin desbordamientos.
/// </summary>
public static class RandomNumberPicker
{
    public const int MinCount = 1;
    public const int MaxCount = 100;

    /// <summary>Interpreta un número entero con signo opcional (sin separadores).</summary>
    public static bool TryParseRangeValue(string? text, out long value) =>
        long.TryParse(
            (text ?? string.Empty).Trim(),
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out value);

    /// <summary>
    /// Cantidad de valores del rango inclusivo. Devuelve 0 cuando el rango
    /// abarca los 2^64 valores posibles de <see cref="long"/>.
    /// </summary>
    public static ulong GetRangeSize(long min, long max)
    {
        if (min > max)
            throw new ArgumentOutOfRangeException(nameof(min), "El mínimo debe ser menor o igual que el máximo.");

        ulong difference = unchecked((ulong)max - (ulong)min);
        return unchecked(difference + 1);
    }

    public static bool HasEnoughUniqueNumbers(long min, long max, int count)
    {
        if (count < MinCount)
            return false;

        ulong rangeSize = GetRangeSize(min, max);
        return rangeSize == 0 || (ulong)count <= rangeSize;
    }

    /// <summary>
    /// Genera <paramref name="count"/> números aleatorios entre
    /// <paramref name="min"/> y <paramref name="max"/>, ambos incluidos.
    /// </summary>
    public static IReadOnlyList<long> Generate(long min, long max, int count, bool allowRepeats)
    {
        if (min > max)
            throw new ArgumentOutOfRangeException(nameof(min), "El mínimo debe ser menor o igual que el máximo.");
        if (count < MinCount || count > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(count), $"La cantidad debe estar entre {MinCount} y {MaxCount}.");

        ulong rangeSize = GetRangeSize(min, max);
        if (!allowRepeats && rangeSize != 0 && (ulong)count > rangeSize)
            throw new ArgumentException("No hay suficientes números distintos en el rango.", nameof(count));

        if (allowRepeats)
        {
            var repeated = new List<long>(count);
            for (int i = 0; i < count; i++)
                repeated.Add(NextInclusive(min, max, rangeSize));

            return repeated;
        }

        // Si se piden todos los valores del rango, se generan todos y se mezclan.
        if (rangeSize != 0 && (ulong)count == rangeSize)
        {
            var all = new List<long>(count);
            long current = min;
            while (true)
            {
                all.Add(current);
                if (current == max)
                    break;
                current++;
            }

            Shuffle(all);
            return all;
        }

        var unique = new List<long>(count);
        var used = new HashSet<long>();
        while (unique.Count < count)
        {
            long value = NextInclusive(min, max, rangeSize);
            if (used.Add(value))
                unique.Add(value);
        }

        return unique;
    }

    private static long NextInclusive(long min, long max, ulong rangeSize)
    {
        if (min == max)
            return min;

        // rangeSize == 0 representa el rango completo de 64 bits (2^64 valores).
        if (rangeSize == 0)
            return unchecked((long)NextRandomUInt64());

        // Muestreo por rechazo para que todos los valores tengan la misma probabilidad.
        ulong threshold = unchecked(0UL - rangeSize) % rangeSize;
        while (true)
        {
            ulong random = NextRandomUInt64();
            if (random >= threshold)
                return unchecked((long)((ulong)min + random % rangeSize));
        }
    }

    private static ulong NextRandomUInt64()
    {
        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        Random.Shared.NextBytes(bytes);
        return BitConverter.ToUInt64(bytes);
    }

    private static void Shuffle(IList<long> values)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
