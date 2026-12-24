using app.Services;

namespace app.Ui;

/// <summary>
/// Estilo de los botones "de opción" (tema, unidad, referencia de calibración):
/// plano, con borde fino y resaltado en el color de énfasis cuando está seleccionado.
/// </summary>
public static class ChoiceButton
{
    public static void SetSelected(Button button, bool selected)
    {
        ThemeService theme = AppServices.Theme;

        button.BorderWidth = 1;
        button.CornerRadius = 8;

        if (selected)
        {
            button.BackgroundColor = theme.Accent;
            button.BorderColor = theme.Accent;
            button.TextColor = Colors.White;
        }
        else
        {
            button.BackgroundColor = Colors.Transparent;
            button.BorderColor = theme.Border;
            button.TextColor = theme.TextPrimary;
        }
    }
}
