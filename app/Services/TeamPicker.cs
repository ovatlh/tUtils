using System.Globalization;

namespace app.Services;

/// <summary>
/// Forma equipos a partir de una lista de nombres escrita por el usuario (uno
/// por línea) y un tamaño de equipo configurable. Los nombres se mezclan al
/// azar y el último equipo puede quedar con menos integrantes.
/// </summary>
public static class TeamPicker
{
    public const int MinTeamSize = 1;

    /// <summary>Interpreta un tamaño de equipo como entero positivo.</summary>
    public static bool TryParseTeamSize(string? text, out int teamSize) =>
        int.TryParse(
            (text ?? string.Empty).Trim(),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out teamSize) &&
        teamSize >= MinTeamSize;

    /// <summary>
    /// Separa los nombres por saltos de línea, recorta espacios y descarta las
    /// líneas vacías. Admite finales de línea Windows (\r\n), Unix (\n) y Mac (\r).
    /// </summary>
    public static IReadOnlyList<string> ParseNames(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        string[] lines = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n');

        var names = new List<string>(lines.Length);
        foreach (string line in lines)
        {
            string name = line.Trim();
            if (name.Length > 0)
                names.Add(name);
        }

        return names;
    }

    /// <summary>
    /// Mezcla una copia de los nombres y los reparte en equipos consecutivos
    /// del tamaño indicado. El último equipo puede tener menos integrantes.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<string>> FormTeams(
        IReadOnlyList<string> names,
        int teamSize)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (teamSize < MinTeamSize)
            throw new ArgumentOutOfRangeException(nameof(teamSize), "El tamaño del equipo debe ser al menos 1.");
        if (names.Count == 0)
            return Array.Empty<IReadOnlyList<string>>();

        var shuffled = new List<string>(names);
        Shuffle(shuffled);

        int teamCount = ((shuffled.Count - 1) / teamSize) + 1;
        var teams = new List<IReadOnlyList<string>>(teamCount);
        for (int start = 0; start < shuffled.Count; start += teamSize)
        {
            int length = Math.Min(teamSize, shuffled.Count - start);
            teams.Add(shuffled.GetRange(start, length));
        }

        return teams;
    }

    private static void Shuffle(IList<string> names)
    {
        for (int i = names.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (names[i], names[j]) = (names[j], names[i]);
        }
    }
}
