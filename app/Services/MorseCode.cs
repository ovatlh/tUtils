using System.Text;

namespace app.Services;

/// <summary>
/// Señal de encendido o apagado del código morse, medida en unidades (un punto = 1).
/// </summary>
public readonly record struct MorseSignal(bool IsOn, int Units);

/// <summary>
/// Convierte texto a código morse internacional y a la secuencia de pulsos
/// (encendido/apagado) que se usa para transmitirlo con el flash o la pantalla.
/// </summary>
public static class MorseCode
{
    private static readonly Dictionary<char, string> Table = new()
    {
        // Letras
        ['A'] = ".-",
        ['B'] = "-...",
        ['C'] = "-.-.",
        ['D'] = "-..",
        ['E'] = ".",
        ['F'] = "..-.",
        ['G'] = "--.",
        ['H'] = "....",
        ['I'] = "..",
        ['J'] = ".---",
        ['K'] = "-.-",
        ['L'] = ".-..",
        ['M'] = "--",
        ['N'] = "-.",
        ['O'] = "---",
        ['P'] = ".--.",
        ['Q'] = "--.-",
        ['R'] = ".-.",
        ['S'] = "...",
        ['T'] = "-",
        ['U'] = "..-",
        ['V'] = "...-",
        ['W'] = ".--",
        ['X'] = "-..-",
        ['Y'] = "-.--",
        ['Z'] = "--..",

        // Letras adicionales del español
        ['Ñ'] = "--.--",
        ['Ü'] = "..--",

        // Números
        ['0'] = "-----",
        ['1'] = ".----",
        ['2'] = "..---",
        ['3'] = "...--",
        ['4'] = "....-",
        ['5'] = ".....",
        ['6'] = "-....",
        ['7'] = "--...",
        ['8'] = "---..",
        ['9'] = "----.",

        // Signos
        ['.'] = ".-.-.-",
        [','] = "--..--",
        ['?'] = "..--..",
        ['\''] = ".----.",
        ['!'] = "-.-.--",
        ['/'] = "-..-.",
        ['('] = "-.--.",
        [')'] = "-.--.-",
        ['&'] = ".-...",
        [':'] = "---...",
        [';'] = "-.-.-.",
        ['='] = "-...-",
        ['+'] = ".-.-.",
        ['-'] = "-....-",
        ['_'] = "..--.-",
        ['"'] = ".-..-.",
        ['$'] = "...-..-",
        ['@'] = ".--.-."
    };

    private static readonly Dictionary<string, char> ReverseTable =
        Table.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    /// <summary>
    /// Codifica el texto como puntos y rayas, separando letras con un espacio y
    /// palabras con " / ". Los caracteres sin equivalente morse se omiten.
    /// </summary>
    public static string Encode(string? text) =>
        string.Join(" / ", BuildWords(text).Select(word => string.Join(' ', word)));

    /// <summary>
    /// Decodifica código morse internacional a texto. Las letras se separan con
    /// espacios y las palabras con " / ". Los códigos desconocidos se escriben como "?".
    /// </summary>
    public static string Decode(string? morse)
    {
        if (string.IsNullOrWhiteSpace(morse))
            return string.Empty;

        string normalized = morse
            .Replace('·', '.')
            .Replace('•', '.')
            .Replace('−', '-')
            .Replace('–', '-')
            .Replace('—', '-');

        var words = normalized
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(code => ReverseTable.TryGetValue(code, out char symbol) ? symbol : '?')
                .ToArray())
            .Where(word => word.Length > 0)
            .Select(word => new string(word));

        return string.Join(' ', words);
    }

    /// <summary>
    /// Genera la secuencia de pulsos en unidades morse: punto = 1, raya = 3,
    /// separación entre elementos = 1, entre letras = 3 y entre palabras = 7.
    /// </summary>
    public static IReadOnlyList<MorseSignal> BuildSignals(string? text)
    {
        List<List<string>> words = BuildWords(text);
        var signals = new List<MorseSignal>();

        for (int w = 0; w < words.Count; w++)
        {
            List<string> word = words[w];

            for (int l = 0; l < word.Count; l++)
            {
                string code = word[l];

                for (int e = 0; e < code.Length; e++)
                {
                    signals.Add(new MorseSignal(true, code[e] == '-' ? 3 : 1));

                    if (e < code.Length - 1)
                        signals.Add(new MorseSignal(false, 1));
                }

                if (l < word.Count - 1)
                    signals.Add(new MorseSignal(false, 3));
            }

            if (w < words.Count - 1)
                signals.Add(new MorseSignal(false, 7));
        }

        return signals;
    }

    private static List<List<string>> BuildWords(string? text)
    {
        var words = new List<List<string>>();
        List<string>? current = null;

        foreach (char raw in text ?? string.Empty)
        {
            if (char.IsWhiteSpace(raw))
            {
                if (current is { Count: > 0 })
                {
                    words.Add(current);
                    current = null;
                }

                continue;
            }

            char symbol = Normalize(raw);
            if (!Table.TryGetValue(symbol, out string? code))
                continue;

            current ??= new List<string>();
            current.Add(code);
        }

        if (current is { Count: > 0 })
            words.Add(current);

        return words;
    }

    /// <summary>
    /// Pasa a mayúsculas y quita los acentos de las vocales (Á → A, É → E, ...),
    /// conservando Ñ y Ü porque tienen código morse propio.
    /// </summary>
    private static char Normalize(char c)
    {
        char upper = char.ToUpperInvariant(c);
        if (Table.ContainsKey(upper))
            return upper;

        if (upper >= '\u00C0' && upper <= '\u00FF')
        {
            string decomposed = upper.ToString().Normalize(NormalizationForm.FormD);
            if (decomposed.Length > 0)
            {
                char baseChar = char.ToUpperInvariant(decomposed[0]);
                if (Table.ContainsKey(baseChar))
                    return baseChar;
            }
        }

        return upper;
    }
}
