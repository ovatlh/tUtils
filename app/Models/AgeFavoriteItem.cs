using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using app.Services;

namespace app.Models;

/// <summary>
/// Fecha favorita mostrada en la calculadora de edades. Calcula su edad con la
/// fecha y hora local del dispositivo y actualiza los textos cada medio segundo.
/// </summary>
public sealed class AgeFavoriteItem : INotifyPropertyChanged
{
    private string _name;
    private DateTime _utcDate;
    private string _localDateText;
    private string _yearsText = "0";
    private string _monthsText = "0";
    private string _daysText = "0";
    private string _secondsText = "0";
    private string _yearsLabel;
    private string _monthsLabel;
    private string _daysLabel;
    private string _secondsLabel;
    private string _deleteTitle;
    private string _editTitle;

    public AgeFavoriteItem(AgeFavorite favorite, LocalizationService loc)
    {
        Id = favorite.Id;
        _name = favorite.Name;
        _utcDate = DateTime.SpecifyKind(favorite.UtcDate, DateTimeKind.Utc);

        _localDateText = string.Empty;
        _yearsLabel = loc["Age_YearsLabel"];
        _monthsLabel = loc["Age_MonthsLabel"];
        _daysLabel = loc["Age_DaysLabel"];
        _secondsLabel = loc["Age_SecondsLabel"];
        _deleteTitle = loc["Age_DeleteFavorite"];
        _editTitle = loc["Age_EditFavorite"];

        RefreshDateText();
        UpdateAge(DateTime.Now);
    }

    public int Id { get; }

    public string Name => _name;

    public DateTime UtcDate => _utcDate;

    public DateTime LocalDate => _utcDate.ToLocalTime();

    public string LocalDateText
    {
        get => _localDateText;
        private set => SetField(ref _localDateText, value);
    }

    public string YearsText
    {
        get => _yearsText;
        private set => SetField(ref _yearsText, value);
    }

    public string MonthsText
    {
        get => _monthsText;
        private set => SetField(ref _monthsText, value);
    }

    public string DaysText
    {
        get => _daysText;
        private set => SetField(ref _daysText, value);
    }

    public string SecondsText
    {
        get => _secondsText;
        private set => SetField(ref _secondsText, value);
    }

    public string YearsLabel => _yearsLabel;

    public string MonthsLabel => _monthsLabel;

    public string DaysLabel => _daysLabel;

    public string SecondsLabel => _secondsLabel;

    public string DeleteTitle => _deleteTitle;

    public string EditTitle => _editTitle;

    public void Update(AgeFavorite favorite, LocalizationService loc)
    {
        _name = favorite.Name;
        _utcDate = DateTime.SpecifyKind(favorite.UtcDate, DateTimeKind.Utc);

        _yearsLabel = loc["Age_YearsLabel"];
        _monthsLabel = loc["Age_MonthsLabel"];
        _daysLabel = loc["Age_DaysLabel"];
        _secondsLabel = loc["Age_SecondsLabel"];
        _deleteTitle = loc["Age_DeleteFavorite"];
        _editTitle = loc["Age_EditFavorite"];

        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(UtcDate));
        OnPropertyChanged(nameof(LocalDate));
        OnPropertyChanged(nameof(YearsLabel));
        OnPropertyChanged(nameof(MonthsLabel));
        OnPropertyChanged(nameof(DaysLabel));
        OnPropertyChanged(nameof(SecondsLabel));
        OnPropertyChanged(nameof(DeleteTitle));
        OnPropertyChanged(nameof(EditTitle));

        RefreshDateText();
        UpdateAge(DateTime.Now);
    }

    public void UpdateAge(DateTime nowLocal)
    {
        AgeResult age = AgeCalculator.Between(LocalDate, nowLocal);

        YearsText = age.Years.ToString(CultureInfo.InvariantCulture);
        MonthsText = age.Months.ToString(CultureInfo.InvariantCulture);
        DaysText = age.Days.ToString(CultureInfo.InvariantCulture);
        SecondsText = age.TotalSeconds.ToString("#,##0", CultureInfo.InvariantCulture);
    }

    public void RefreshLocalization(LocalizationService loc)
    {
        _yearsLabel = loc["Age_YearsLabel"];
        _monthsLabel = loc["Age_MonthsLabel"];
        _daysLabel = loc["Age_DaysLabel"];
        _secondsLabel = loc["Age_SecondsLabel"];
        _deleteTitle = loc["Age_DeleteFavorite"];
        _editTitle = loc["Age_EditFavorite"];

        OnPropertyChanged(nameof(YearsLabel));
        OnPropertyChanged(nameof(MonthsLabel));
        OnPropertyChanged(nameof(DaysLabel));
        OnPropertyChanged(nameof(SecondsLabel));
        OnPropertyChanged(nameof(DeleteTitle));
        OnPropertyChanged(nameof(EditTitle));

        RefreshDateText();
        UpdateAge(DateTime.Now);
    }

    private void RefreshDateText() =>
        LocalDateText = LocalDate.ToString("g", CultureInfo.CurrentCulture);

    private void SetField(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (string.Equals(field, value, StringComparison.Ordinal))
            return;

        field = value;
        OnPropertyChanged(propertyName);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public event PropertyChangedEventHandler? PropertyChanged;
}
