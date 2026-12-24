using System.Globalization;
using app.Services;
using Microsoft.Maui.Controls.Shapes;

namespace app.Views;

/// <summary>
/// Selector de equipos: reparte al azar los nombres escritos por el usuario
/// (uno por línea) en equipos del tamaño configurado. Los equipos se enumeran
/// y cada integrante se numera del 1 al tamaño del equipo; el último equipo
/// puede quedar con menos integrantes.
/// </summary>
public partial class TeamPickerPage : ContentPage
{
    private IReadOnlyList<IReadOnlyList<string>> _teams =
        Array.Empty<IReadOnlyList<string>>();

    public TeamPickerPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        SizeEntry.Text = "2";
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se reconstruyen las tarjetas dinámicas para reflejar el tema y el idioma actuales.
        ErrorLbl.IsVisible = false;
        RebuildTeams();
    }

    // ---------------------------------------------------------------- entrada

    private void OnInputChanged(object? sender, TextChangedEventArgs e) => HideError();

    private void OnSizeCompleted(object? sender, EventArgs e) => FormTeams();

    private void HideError()
    {
        if (ErrorLbl is not null)
            ErrorLbl.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ErrorLbl.Text = message;
        ErrorLbl.IsVisible = true;
    }

    private bool TryReadInput(out IReadOnlyList<string> names, out int teamSize)
    {
        names = Array.Empty<string>();
        teamSize = 0;

        LocalizationService loc = AppServices.Loc;

        names = TeamPicker.ParseNames(NamesEditor.Text);
        if (names.Count == 0)
        {
            ShowError(loc["TeamPicker_InvalidNames"]);
            return false;
        }

        if (!TeamPicker.TryParseTeamSize(SizeEntry.Text, out teamSize))
        {
            ShowError(loc["TeamPicker_InvalidSize"]);
            return false;
        }

        return true;
    }

    // --------------------------------------------------------------- equipos

    private void OnFormClicked(object? sender, EventArgs e) => FormTeams();

    private void FormTeams()
    {
        if (!TryReadInput(out IReadOnlyList<string> names, out int teamSize))
            return;

        HideError();

        _teams = TeamPicker.FormTeams(names, teamSize);

        RebuildTeams();
    }

    // -------------------------------------------------------------- resultado

    private void RebuildTeams()
    {
        TeamsList.Children.Clear();

        bool hasTeams = _teams.Count > 0;
        ResultEmptyLbl.IsVisible = !hasTeams;

        for (int teamIndex = 0; teamIndex < _teams.Count; teamIndex++)
            TeamsList.Children.Add(BuildTeamCard(_teams[teamIndex], teamIndex + 1));
    }

    private static Border BuildTeamCard(IReadOnlyList<string> members, int teamNumber)
    {
        ThemeService theme = AppServices.Theme;
        LocalizationService loc = AppServices.Loc;

        var content = new VerticalStackLayout { Spacing = 6 };

        content.Add(new Label
        {
            Text = string.Format(
                CultureInfo.CurrentCulture,
                loc["TeamPicker_TeamTitle"],
                teamNumber),
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = theme.TextPrimary
        });

        for (int memberIndex = 0; memberIndex < members.Count; memberIndex++)
        {
            content.Add(new Label
            {
                Text = string.Format(
                    CultureInfo.CurrentCulture,
                    "{0}. {1}",
                    memberIndex + 1,
                    members[memberIndex]),
                FontSize = 14,
                TextColor = theme.TextPrimary,
                LineBreakMode = LineBreakMode.WordWrap
            });
        }

        return new Border
        {
            Padding = new Thickness(12),
            BackgroundColor = theme.SubtleBackground,
            Stroke = theme.Border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = content
        };
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
