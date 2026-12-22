using System.Collections.ObjectModel;
using System.Globalization;
using app.Models;
using app.Services;

namespace app.Views;

public partial class AgeCalculatorPage : ContentPage
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(500);

    private readonly ObservableCollection<AgeFavoriteItem> _favorites = new();
    private IDispatcherTimer? _timer;
    private string _appliedLanguage = string.Empty;
    private bool _favoritesVisible;
    private bool _favoritesLoaded;
    private AgeFavoriteItem? _editingFavorite;

    public AgeCalculatorPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        BindableLayout.SetItemsSource(FavoritesList, _favorites);

        DateTime now = DateTime.Now;

        // La fecha de inicio queda vacía; la de fin parte de la fecha y hora actuales.
        FirstDatePicker.Date = null;
        FirstTimePicker.Time = null;
        SecondDatePicker.Date = now.Date;
        SecondTimePicker.Time = new TimeSpan(now.Hour, now.Minute, now.Second);

        _appliedLanguage = AppServices.Loc.CurrentLanguage.Code;

        RefreshFavoriteEditorTexts();
        ApplyFavoritesVisibility();
        RefreshComparison();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        string language = AppServices.Loc.CurrentLanguage.Code;
        if (!string.Equals(language, _appliedLanguage, StringComparison.OrdinalIgnoreCase))
        {
            _appliedLanguage = language;

            foreach (AgeFavoriteItem item in _favorites)
                item.RefreshLocalization(AppServices.Loc);

            SortFavorites();
        }

        RefreshToggleButtonText();
        RefreshFavoriteEditorTexts();
        RefreshComparison();

        if (_favoritesVisible)
        {
            EnsureFavoritesLoaded();
            UpdateFavoriteTimer();
        }
    }

    protected override void OnDisappearing()
    {
        StopTimer();
        base.OnDisappearing();
    }

    private void OnDateSelected(object? sender, DateChangedEventArgs e)
    {
        // Al elegir la fecha de inicio se usa medianoche por defecto si aún no hay hora.
        if (ReferenceEquals(sender, FirstDatePicker) &&
            FirstDatePicker.Date is not null &&
            FirstTimePicker.Time is null)
        {
            FirstTimePicker.Time = TimeSpan.Zero;
        }

        RefreshComparison();
    }

    private void OnTimeSelected(object? sender, TimeChangedEventArgs e) => RefreshComparison();

    private void RefreshComparison()
    {
        if (!TryReadComparisonDates(out DateTime first, out DateTime second))
        {
            ShowEmptyComparison();
            return;
        }

        AgeResult age = AgeCalculator.Between(first, second);

        ResultYearsLbl.Text = age.Years.ToString(CultureInfo.InvariantCulture);
        ResultMonthsLbl.Text = age.Months.ToString(CultureInfo.InvariantCulture);
        ResultDaysLbl.Text = age.Days.ToString(CultureInfo.InvariantCulture);
        ResultSecondsLbl.Text = age.TotalSeconds.ToString("#,##0", CultureInfo.InvariantCulture);
    }

    private void ShowEmptyComparison()
    {
        ResultYearsLbl.Text = "—";
        ResultMonthsLbl.Text = "—";
        ResultDaysLbl.Text = "—";
        ResultSecondsLbl.Text = "—";
    }

    private bool TryReadComparisonDates(out DateTime first, out DateTime second)
    {
        DateTime? firstDate = FirstDatePicker.Date;
        DateTime? secondDate = SecondDatePicker.Date;
        TimeSpan? secondTime = SecondTimePicker.Time;

        if (firstDate is null || secondDate is null || secondTime is null)
        {
            first = default;
            second = default;
            return false;
        }

        TimeSpan firstTime = FirstTimePicker.Time ?? TimeSpan.Zero;

        first = DateTime.SpecifyKind(firstDate.Value.Date + firstTime, DateTimeKind.Local);
        second = DateTime.SpecifyKind(secondDate.Value.Date + secondTime.Value, DateTimeKind.Local);
        return true;
    }

    private void UpdateFavoriteAges(DateTime nowLocal)
    {
        foreach (AgeFavoriteItem item in _favorites)
            item.UpdateAge(nowLocal);
    }

    private void EnsureFavoritesLoaded()
    {
        if (_favoritesLoaded)
            return;

        _favoritesLoaded = true;

        List<AgeFavorite> favorites = AgeFavoriteStore.GetAll()
            .OrderBy(favorite => favorite.Name, CreateNameComparer())
            .ToList();

        foreach (AgeFavorite favorite in favorites)
            _favorites.Add(new AgeFavoriteItem(favorite, AppServices.Loc));

        UpdateFavoritesEmptyHint();
    }

    private static StringComparer CreateNameComparer() =>
        StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);

    private int FindFavoriteInsertIndex(string name, AgeFavoriteItem? exclude = null)
    {
        StringComparer comparer = CreateNameComparer();
        int index = 0;

        foreach (AgeFavoriteItem existing in _favorites)
        {
            if (ReferenceEquals(existing, exclude))
                continue;

            if (comparer.Compare(existing.Name, name) > 0)
                break;

            index++;
        }

        return index;
    }

    private void RepositionFavorite(AgeFavoriteItem item)
    {
        int oldIndex = _favorites.IndexOf(item);
        if (oldIndex < 0)
            return;

        int newIndex = FindFavoriteInsertIndex(item.Name, item);
        if (newIndex == oldIndex)
            return;

        _favorites.RemoveAt(oldIndex);
        _favorites.Insert(newIndex, item);
    }

    private void SortFavorites()
    {
        if (_favorites.Count < 2)
            return;

        List<AgeFavoriteItem> sorted = _favorites
            .OrderBy(item => item.Name, CreateNameComparer())
            .ToList();

        for (int i = 0; i < sorted.Count; i++)
        {
            int currentIndex = _favorites.IndexOf(sorted[i]);
            if (currentIndex != i)
                _favorites.Move(currentIndex, i);
        }
    }

    private void OnToggleFavoritesClicked(object? sender, EventArgs e)
    {
        _favoritesVisible = !_favoritesVisible;

        if (_favoritesVisible)
            EnsureFavoritesLoaded();

        ApplyFavoritesVisibility();
        UpdateFavoriteTimer();
    }

    private void ApplyFavoritesVisibility()
    {
        FavoritesSection.IsVisible = _favoritesVisible;
        RefreshToggleButtonText();
        UpdateFavoritesEmptyHint();
    }

    private void RefreshToggleButtonText() =>
        ToggleFavoritesBtn.Text = AppServices.Loc[
            _favoritesVisible ? "Age_HideFavorites" : "Age_ShowFavorites"];

    private void UpdateFavoritesEmptyHint() =>
        FavoritesEmptyLbl.IsVisible = _favorites.Count == 0;

    private void OnNewFavoriteClicked(object? sender, EventArgs e)
    {
        _editingFavorite = null;

        DateTime now = DateTime.Now;
        FavoriteNameEntry.Text = string.Empty;
        FavoriteDatePicker.Date = now.Date;
        FavoriteTimePicker.Time = new TimeSpan(now.Hour, now.Minute, 0);
        FavoriteErrorLbl.IsVisible = false;

        RefreshFavoriteEditorTexts();
        NewFavoritePanel.IsVisible = true;
        ScrollEditorIntoView();

        Dispatcher.Dispatch(() => FavoriteNameEntry.Focus());
    }

    private void OnEditFavoriteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: AgeFavoriteItem item })
            return;

        _editingFavorite = item;

        DateTime localDate = item.LocalDate;
        FavoriteNameEntry.Text = item.Name;
        FavoriteDatePicker.Date = localDate.Date;
        FavoriteTimePicker.Time = new TimeSpan(localDate.Hour, localDate.Minute, 0);
        FavoriteErrorLbl.IsVisible = false;

        RefreshFavoriteEditorTexts();
        NewFavoritePanel.IsVisible = true;
        ScrollEditorIntoView();

        Dispatcher.Dispatch(() => FavoriteNameEntry.Focus());
    }

    private void OnCancelFavoriteClicked(object? sender, EventArgs e) => CloseFavoriteEditor();

    private void CloseFavoriteEditor()
    {
        _editingFavorite = null;
        NewFavoritePanel.IsVisible = false;
        FavoriteErrorLbl.IsVisible = false;
        FavoriteNameEntry.Text = string.Empty;
        RefreshFavoriteEditorTexts();
    }

    private void RefreshFavoriteEditorTexts()
    {
        LocalizationService loc = AppServices.Loc;
        bool editing = _editingFavorite is not null;

        FavoriteEditorTitleLbl.Text = editing
            ? loc["Age_EditFavorite"]
            : loc["Age_NewFavoriteTitle"];
        SaveFavoriteBtn.Text = editing
            ? loc["Age_UpdateFavorite"]
            : loc["Age_SaveFavorite"];
    }

    private void ScrollEditorIntoView()
    {
        Dispatcher.Dispatch(() =>
        {
            _ = PageScroll.ScrollToAsync(NewFavoritePanel, ScrollToPosition.MakeVisible, true);
        });
    }

    private void OnSaveFavoriteClicked(object? sender, EventArgs e)
    {
        string name = (FavoriteNameEntry.Text ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            FavoriteErrorLbl.Text = AppServices.Loc["Age_FavoriteNameRequired"];
            FavoriteErrorLbl.IsVisible = true;
            return;
        }

        DateTime localDate = ReadLocalDate(FavoriteDatePicker, FavoriteTimePicker);
        DateTime utcDate = ToUtc(localDate);

        if (_editingFavorite is AgeFavoriteItem editing)
        {
            AgeFavorite updated = AgeFavoriteStore.Update(editing.Id, name, utcDate);
            editing.Update(updated, AppServices.Loc);
            RepositionFavorite(editing);
        }
        else
        {
            EnsureFavoritesLoaded();

            AgeFavorite favorite = AgeFavoriteStore.Add(name, utcDate);
            var item = new AgeFavoriteItem(favorite, AppServices.Loc);
            _favorites.Insert(FindFavoriteInsertIndex(item.Name), item);

            _favoritesVisible = true;
            ApplyFavoritesVisibility();
            UpdateFavoriteTimer();
        }

        CloseFavoriteEditor();
    }

    private async void OnDeleteFavoriteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: AgeFavoriteItem item })
            return;

        LocalizationService loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["Age_DeleteTitle"],
            string.Format(CultureInfo.CurrentCulture, loc["Age_DeleteMessage"], item.Name),
            loc["Common_Delete"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        if (ReferenceEquals(_editingFavorite, item))
            CloseFavoriteEditor();

        AgeFavoriteStore.Delete(item.Id);
        _favorites.Remove(item);
        UpdateFavoritesEmptyHint();
        UpdateFavoriteTimer();
    }

    private static DateTime ReadLocalDate(DatePicker datePicker, TimePicker timePicker)
    {
        DateTime? selectedDate = datePicker.Date;
        TimeSpan? selectedTime = timePicker.Time;

        DateTime date = selectedDate ?? DateTime.Today;
        TimeSpan time = selectedTime ?? TimeSpan.Zero;

        return DateTime.SpecifyKind(date.Date + time, DateTimeKind.Local);
    }

    private static DateTime ToUtc(DateTime localDate)
    {
        DateTime local = DateTime.SpecifyKind(localDate, DateTimeKind.Local);
        if (TimeZoneInfo.Local.IsInvalidTime(local))
            local = local.AddHours(1);

        return local.ToUniversalTime();
    }

    private void UpdateFavoriteTimer()
    {
        if (_favoritesVisible && _favorites.Count > 0)
        {
            UpdateFavoriteAges(DateTime.Now);
            StartTimer();
        }
        else
        {
            StopTimer();
        }
    }

    private void StartTimer()
    {
        if (_timer is null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = RefreshInterval;
            _timer.Tick += OnTimerTick;
        }

        if (!_timer.IsRunning)
            _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer is { IsRunning: true })
            _timer.Stop();
    }

    private void OnTimerTick(object? sender, EventArgs e) =>
        UpdateFavoriteAges(DateTime.Now);

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
