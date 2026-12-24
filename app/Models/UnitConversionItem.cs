using System.ComponentModel;
using System.Runtime.CompilerServices;
using app.Services;

namespace app.Models;

/// <summary>
/// Conversión agregada por el usuario a la lista del conversor de unidades.
/// Conserva la unidad destino elegida y recalcula el resultado cuando cambia
/// el número escrito o el idioma.
/// </summary>
public sealed class UnitConversionItem : INotifyPropertyChanged
{
    private readonly UnitCategory _category;
    private LocalizationService _loc;

    private UnitDefinition _sourceUnit;
    private double? _inputValue;
    private int _targetIndex;
    private IReadOnlyList<string> _targetNames;
    private string _targetTitle;
    private string _removeTitle;

    public UnitConversionItem(
        UnitCategory category,
        UnitDefinition sourceUnit,
        int targetIndex,
        LocalizationService loc)
    {
        _category = category;
        _loc = loc;
        _sourceUnit = sourceUnit;
        _targetIndex = targetIndex;
        _targetNames = BuildTargetNames(loc);
        _targetTitle = loc["UnitConv_TargetTitle"];
        _removeTitle = loc["UnitConv_Remove"];
    }

    public UnitDefinition SourceUnit
    {
        get => _sourceUnit;
        set
        {
            if (ReferenceEquals(_sourceUnit, value))
                return;

            _sourceUnit = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SourceText));
            OnPropertyChanged(nameof(ResultText));
        }
    }

    public IReadOnlyList<string> TargetNames
    {
        get => _targetNames;
        private set
        {
            _targetNames = value;
            OnPropertyChanged();
        }
    }

    public int TargetIndex
    {
        get => _targetIndex;
        set
        {
            if (_targetIndex == value)
                return;

            _targetIndex = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ResultText));
        }
    }

    public double? InputValue
    {
        get => _inputValue;
        set
        {
            if (_inputValue == value)
                return;

            _inputValue = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SourceText));
            OnPropertyChanged(nameof(ResultText));
        }
    }

    public string TargetTitle => _targetTitle;

    public string RemoveTitle => _removeTitle;

    public string SourceText
    {
        get
        {
            if (_inputValue is not double value)
                return "—";

            return $"{UnitConversion.FormatNumber(value)} {_sourceUnit.DisplaySymbol(_loc)}";
        }
    }

    public string ResultText
    {
        get
        {
            if (_inputValue is not double value ||
                _targetIndex < 0 ||
                _targetIndex >= _category.Units.Count)
            {
                return "—";
            }

            UnitDefinition target = _category.Units[_targetIndex];
            double result = UnitConversion.Convert(value, _sourceUnit, target);
            return $"{UnitConversion.FormatNumber(result)} {target.DisplaySymbol(_loc)}";
        }
    }

    public void RefreshLocalization(LocalizationService loc)
    {
        _loc = loc;

        int selected = _targetIndex;

        _targetNames = BuildTargetNames(loc);
        OnPropertyChanged(nameof(TargetNames));

        // Al cambiar ItemsSource el Picker puede reiniciar SelectedIndex; se restaura.
        _targetIndex = -1;
        TargetIndex = Math.Clamp(selected, 0, _targetNames.Count - 1);

        _targetTitle = loc["UnitConv_TargetTitle"];
        _removeTitle = loc["UnitConv_Remove"];
        OnPropertyChanged(nameof(TargetTitle));
        OnPropertyChanged(nameof(RemoveTitle));
        OnPropertyChanged(nameof(SourceText));
        OnPropertyChanged(nameof(ResultText));
    }

    private IReadOnlyList<string> BuildTargetNames(LocalizationService loc) =>
        _category.Units.Select(unit => unit.DisplayName(loc)).ToArray();

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public event PropertyChangedEventHandler? PropertyChanged;
}
