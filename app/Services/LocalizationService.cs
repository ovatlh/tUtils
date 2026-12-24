using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace app.Services;

/// <summary>Idioma disponible en la aplicación.</summary>
/// <param name="Code">Cultura .NET, por ejemplo "es-MX".</param>
/// <param name="Name">Nombre del idioma tal como lo debe ver el usuario.</param>
public sealed record LanguageInfo(string Code, string Name);

/// <summary>
/// Localización de la aplicación. Los textos viven en archivos .resx:
/// <c>Resources/Strings/Strings.resx</c> (idioma neutro, español) y
/// <c>Resources/Strings/Strings.&lt;cultura&gt;.resx</c> para cada idioma nuevo.
/// Para agregar un idioma basta con crear su .resx y registrarlo en <see cref="Languages"/>.
/// </summary>
public sealed class LocalizationService : INotifyPropertyChanged
{
    private static readonly ResourceManager ResourceManager =
        new("app.Resources.Strings.Strings", typeof(LocalizationService).Assembly);

    public static readonly LanguageInfo SpanishMexico = new("es-MX", "Español (México)");
    public static readonly LanguageInfo EnglishUnitedStates = new("en-US", "English (United States)");

    /// <summary>Lista de idiomas soportados. Agregar aquí un nuevo idioma es suficiente.</summary>
    public IReadOnlyList<LanguageInfo> Languages { get; } = new List<LanguageInfo>
    {
        SpanishMexico,
        EnglishUnitedStates
    };

    public LanguageInfo CurrentLanguage { get; private set; } = SpanishMexico;

    public CultureInfo CurrentCulture => new(CurrentLanguage.Code);

    /// <summary>Obtiene el texto localizado para la clave indicada.</summary>
    public string this[string key] => ResourceManager.GetString(key, CurrentCulture) ?? key;

    /// <summary>Cambia el idioma. Devuelve <c>true</c> si el idioma era distinto.</summary>
    public bool SetLanguage(string code)
    {
        LanguageInfo language = Languages.FirstOrDefault(item =>
                                    string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase))
                                ?? SpanishMexico;

        if (language == CurrentLanguage)
            return false;

        CurrentLanguage = language;
        ApplyCulture();
        return true;
    }

    private void ApplyCulture()
    {
        CultureInfo culture = CurrentCulture;

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;

        // "Item" es el nombre del indexador: notifica a los enlaces {Binding [clave]}.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
