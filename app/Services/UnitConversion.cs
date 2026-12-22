using System.Globalization;

namespace app.Services;

/// <summary>Unidad de medida y su equivalencia con la unidad base de su magnitud.</summary>
public sealed class UnitDefinition
{
    private readonly double _factor;
    private readonly Func<double, double>? _toBase;
    private readonly Func<double, double>? _fromBase;

    public UnitDefinition(
        string nameKey,
        string symbol,
        double factor = 1,
        Func<double, double>? toBase = null,
        Func<double, double>? fromBase = null,
        bool isBase = false)
    {
        NameKey = nameKey;
        Symbol = symbol;
        _factor = factor;
        _toBase = toBase;
        _fromBase = fromBase;
        IsBase = isBase;
    }

    public string NameKey { get; }

    public string Symbol { get; }

    public bool IsBase { get; }

    public double ToBase(double value) =>
        _toBase is not null ? _toBase(value) : value * _factor;

    public double FromBase(double value) =>
        _fromBase is not null ? _fromBase(value) : value / _factor;

    public string DisplayName(LocalizationService loc) => loc[NameKey];
}

/// <summary>Magnitud (longitud, tiempo, masa, etc.) con sus unidades disponibles.</summary>
public sealed class UnitCategory
{
    public UnitCategory(string nameKey, params UnitDefinition[] units)
    {
        NameKey = nameKey;
        Units = units;
        BaseUnitIndex = Array.FindIndex(units, unit => unit.IsBase);
        if (BaseUnitIndex < 0)
            throw new ArgumentException("Each category needs a base unit.", nameof(units));

        BaseUnit = units[BaseUnitIndex];
    }

    public string NameKey { get; }

    public IReadOnlyList<UnitDefinition> Units { get; }

    public int BaseUnitIndex { get; }

    public UnitDefinition BaseUnit { get; }

    public string DisplayName(LocalizationService loc) => loc[NameKey];
}

/// <summary>
/// Catálogo de magnitudes y unidades del conversor. Para agregar una unidad
/// basta con añadir otro <see cref="UnitDefinition"/> a su magnitud y su texto
/// en los archivos .resx.
/// </summary>
public static class UnitConversion
{
    public static IReadOnlyList<UnitCategory> Categories { get; } = new List<UnitCategory>
    {
        new(
            "UnitConv_Category_Length",
            Linear("UnitConv_Unit_Millimeter", "mm", 0.001),
            Linear("UnitConv_Unit_Centimeter", "cm", 0.01),
            Linear("UnitConv_Unit_Meter", "m", 1, isBase: true),
            Linear("UnitConv_Unit_Kilometer", "km", 1000),
            Linear("UnitConv_Unit_Inch", "in", 0.0254),
            Linear("UnitConv_Unit_Foot", "ft", 0.3048),
            Linear("UnitConv_Unit_Yard", "yd", 0.9144),
            Linear("UnitConv_Unit_Mile", "mi", 1609.344)),

        new(
            "UnitConv_Category_Time",
            Linear("UnitConv_Unit_Millisecond", "ms", 0.001),
            Linear("UnitConv_Unit_Second", "s", 1, isBase: true),
            Linear("UnitConv_Unit_Minute", "min", 60),
            Linear("UnitConv_Unit_Hour", "h", 3600),
            Linear("UnitConv_Unit_Day", "d", 86400)),

        new(
            "UnitConv_Category_Mass",
            Linear("UnitConv_Unit_Milligram", "mg", 1e-6),
            Linear("UnitConv_Unit_Gram", "g", 0.001),
            Linear("UnitConv_Unit_Kilogram", "kg", 1, isBase: true),
            Linear("UnitConv_Unit_Tonne", "t", 1000),
            Linear("UnitConv_Unit_Ounce", "oz", 0.028349523125),
            Linear("UnitConv_Unit_Pound", "lb", 0.45359237)),

        new(
            "UnitConv_Category_Current",
            Linear("UnitConv_Unit_Milliampere", "mA", 0.001),
            Linear("UnitConv_Unit_Ampere", "A", 1, isBase: true),
            Linear("UnitConv_Unit_Kiloampere", "kA", 1000)),

        new(
            "UnitConv_Category_Temperature",
            new UnitDefinition(
                "UnitConv_Unit_Celsius",
                "°C",
                toBase: value => value + 273.15,
                fromBase: value => value - 273.15),
            new UnitDefinition(
                "UnitConv_Unit_Fahrenheit",
                "°F",
                toBase: value => (value - 32) * 5 / 9 + 273.15,
                fromBase: value => (value - 273.15) * 9 / 5 + 32),
            Linear("UnitConv_Unit_Kelvin", "K", 1, isBase: true)),

        new(
            "UnitConv_Category_Amount",
            Linear("UnitConv_Unit_Millimole", "mmol", 0.001),
            Linear("UnitConv_Unit_Micromole", "µmol", 1e-6),
            Linear("UnitConv_Unit_Mole", "mol", 1, isBase: true),
            Linear("UnitConv_Unit_Kilomole", "kmol", 1000)),

        new(
            "UnitConv_Category_Intensity",
            Linear("UnitConv_Unit_Millicandela", "mcd", 0.001),
            Linear("UnitConv_Unit_Candela", "cd", 1, isBase: true))
    };

    private static UnitDefinition Linear(
        string nameKey,
        string symbol,
        double factor,
        bool isBase = false) => new(nameKey, symbol, factor, isBase: isBase);

    public static double Convert(double value, UnitDefinition from, UnitDefinition to) =>
        to.FromBase(from.ToBase(value));

    /// <summary>Formato compacto y legible para los resultados de conversión.</summary>
    public static string FormatNumber(double value)
    {
        if (!double.IsFinite(value))
            return "—";

        if (value == 0)
            return "0";

        double absolute = Math.Abs(value);
        if (absolute >= 1e12 || absolute < 1e-9)
            return value.ToString("0.######E+0", CultureInfo.CurrentCulture);

        return value.ToString("0.############", CultureInfo.CurrentCulture);
    }
}
