using app.Services;

namespace app.Views;

public partial class MorseDecoderPage : ContentPage
{
    public MorseDecoderPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        UpdateResult();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateResult();
    }

    private void OnMorseChanged(object? sender, TextChangedEventArgs e) => UpdateResult();

    private void OnAddTokenClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: string token })
            return;

        MorseEditor.Text = (MorseEditor.Text ?? string.Empty) + token;
    }

    private void OnDeleteLastClicked(object? sender, EventArgs e)
    {
        string text = MorseEditor.Text ?? string.Empty;
        if (text.Length == 0)
            return;

        MorseEditor.Text = text[..^1];
    }

    private async void OnClearClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(MorseEditor.Text))
            return;

        var loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["MorseDecode_ClearConfirmTitle"],
            loc["MorseDecode_ClearConfirmMessage"],
            loc["MorseDecode_ClearConfirmAccept"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        MorseEditor.Text = string.Empty;
    }

    private void UpdateResult()
    {
        string decoded = MorseCode.Decode(MorseEditor.Text);
        ResultLbl.Text = decoded.Length > 0 ? decoded : "—";
    }
}
