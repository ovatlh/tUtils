using System.Globalization;
using app.Controls;
using app.Models;
using app.Services;
using Microsoft.Maui.Controls.Shapes;

namespace app.Views;

/// <summary>
/// Pantalla para crear o editar una luz de emergencia personalizada:
/// vista previa animada de la secuencia, nombre, pasos con dos selectores de
/// color, duración, intercambio de colores, eliminación con confirmación y
/// reordenamiento de pasos manteniendo presionado y arrastrando.
/// </summary>
public partial class CustomLightEditorPage : ContentPage, IQueryAttributable
{
    private static readonly Color DefaultTopColor = Color.FromArgb("#FF2D2D");
    private static readonly Color DefaultBottomColor = Color.FromArgb("#1E6BFF");
    private static readonly Color DeleteColor = Color.FromArgb("#E5484D");

    private sealed class StepEditor
    {
        public Color Top { get; set; } = DefaultTopColor;

        public Color Bottom { get; set; } = DefaultBottomColor;

        public double Units { get; set; } = EmergencyLightStep.DefaultUnits;
    }

    private readonly List<StepEditor> _steps = new();

    private int _editId;
    private bool _loaded;
    private int _baseStepMs = EmergencyLightSettings.DefaultStepMilliseconds;

    private CancellationTokenSource? _previewCts;

    private StepEditor? _draggedStep;
    private Border? _dragTargetCard;

    public CustomLightEditorPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out object? value) &&
            int.TryParse(value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
        {
            _editId = id;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _baseStepMs = EmergencyLightSettings.LoadStepMilliseconds();

        if (!_loaded)
        {
            _loaded = true;
            LoadLight();
        }

        // Se reconstruye la lista para reflejar el idioma o el tema actuales.
        BuildStepsList();
        RestartPreview();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopPreview();
    }

    // ------------------------------------------------------------------ carga

    private void LoadLight()
    {
        if (_editId > 0)
        {
            CustomLight? existing = CustomLightStore.Get(_editId);
            if (existing is null)
            {
                _editId = 0;
                return;
            }

            NameEntry.Text = existing.Name;
            DeleteBtn.IsVisible = true;

            foreach (EmergencyLightStep step in existing.Steps)
            {
                _steps.Add(new StepEditor
                {
                    Top = step.Top ?? Colors.Black,
                    Bottom = step.Bottom ?? Colors.Black,
                    Units = Math.Clamp(step.Units, EmergencyLightStep.MinUnits, EmergencyLightStep.MaxUnits)
                });
            }
        }

        // Una luz nueva empieza con un paso editable para mostrar la vista previa de inmediato.
        if (_steps.Count == 0 && _editId <= 0)
            _steps.Add(new StepEditor());
    }

    // ------------------------------------------------------------------ pasos

    private void BuildStepsList()
    {
        StepsList.Children.Clear();

        for (int index = 0; index < _steps.Count; index++)
            StepsList.Children.Add(BuildStepCard(_steps[index], index));

        EmptyStepsLbl.IsVisible = _steps.Count == 0;
        PreviewInfoLbl.Text = string.Format(
            CultureInfo.CurrentCulture,
            AppServices.Loc["Editor_PreviewInfo"],
            _baseStepMs);
    }

    private Border BuildStepCard(StepEditor step, int index)
    {
        var loc = AppServices.Loc;
        Color cardBackground = AppServices.Theme.IsDark ? Color.FromArgb("#262626") : Colors.White;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

        // ------------------------------------------- selectores de color
        var topPicker = new ColorPicker
        {
            SelectedColor = step.Top,
            SupportsAlpha = false,
            Title = loc["Picker_TopColor"]
        };
        topPicker.SelectedColorChanged += (_, e) =>
        {
            step.Top = e.NewColor;
            RestartPreview();
        };

        var bottomPicker = new ColorPicker
        {
            SelectedColor = step.Bottom,
            SupportsAlpha = false,
            Title = loc["Picker_BottomColor"]
        };
        bottomPicker.SelectedColorChanged += (_, e) =>
        {
            step.Bottom = e.NewColor;
            RestartPreview();
        };

        var topColumn = new VerticalStackLayout { Spacing = 4 };
        topColumn.Children.Add(new Label
        {
            Text = loc["Editor_Top"],
            FontSize = 10,
            TextColor = textSecondary,
            HorizontalTextAlignment = TextAlignment.Center
        });
        topColumn.Children.Add(topPicker);

        var bottomColumn = new VerticalStackLayout { Spacing = 4 };
        bottomColumn.Children.Add(new Label
        {
            Text = loc["Editor_Bottom"],
            FontSize = 10,
            TextColor = textSecondary,
            HorizontalTextAlignment = TextAlignment.Center
        });
        bottomColumn.Children.Add(bottomPicker);

        // ------------------------------------------------------------ duración
        var durationValueLbl = new Label
        {
            Text = FormatUnits(step.Units),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var durationMsLbl = new Label
        {
            Text = FormatMilliseconds(step.Units),
            FontSize = 10,
            TextColor = textSecondary,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var stepper = new Stepper
        {
            Minimum = EmergencyLightStep.MinUnits,
            Maximum = EmergencyLightStep.MaxUnits,
            Increment = EmergencyLightStep.UnitsIncrement,
            Value = step.Units,
            HorizontalOptions = LayoutOptions.Center
        };

        stepper.ValueChanged += (_, e) =>
        {
            step.Units = Math.Round(
                Math.Clamp(e.NewValue, EmergencyLightStep.MinUnits, EmergencyLightStep.MaxUnits),
                2);
            durationValueLbl.Text = FormatUnits(step.Units);
            durationMsLbl.Text = FormatMilliseconds(step.Units);
            RestartPreview();
        };

        var durationColumn = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center
        };
        durationColumn.Children.Add(new Label
        {
            Text = loc["Editor_Duration"],
            FontSize = 10,
            TextColor = textSecondary,
            HorizontalTextAlignment = TextAlignment.Center
        });
        durationColumn.Children.Add(durationValueLbl);
        durationColumn.Children.Add(durationMsLbl);
        durationColumn.Children.Add(stepper);

        // -------------------------------------------- encabezado: orden y acciones
        var dragHandle = new Label
        {
            Text = "≡",
            FontSize = 20,
            TextColor = textSecondary,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(2, 0, 4, 0)
        };
        SemanticProperties.SetDescription(dragHandle, loc["Editor_ReorderHint"]);

        var numberLbl = new Label
        {
            Text = string.Format(CultureInfo.CurrentCulture, loc["Editor_StepNumber"], index + 1),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        };

        var cloneButton = new Button
        {
            Text = loc["Common_Clone"],
            FontSize = 10,
            Padding = new Thickness(6, 0),
            MinimumHeightRequest = 34,
            HeightRequest = 34,
            MinimumWidthRequest = 44,
            BackgroundColor = Colors.Transparent,
            TextColor = AppServices.Theme.Accent,
            BorderColor = border,
            BorderWidth = 1,
            CornerRadius = 8,
            VerticalOptions = LayoutOptions.Center
        };
        cloneButton.Clicked += (_, _) => CloneStep(step);

        var swapButton = new Button
        {
            Text = loc["Editor_Swap"],
            FontSize = 10,
            Padding = new Thickness(6, 0),
            MinimumHeightRequest = 34,
            HeightRequest = 34,
            MinimumWidthRequest = 44,
            BackgroundColor = Colors.Transparent,
            TextColor = AppServices.Theme.Accent,
            BorderColor = border,
            BorderWidth = 1,
            CornerRadius = 8,
            VerticalOptions = LayoutOptions.Center
        };
        swapButton.Clicked += (_, _) => SwapStepColors(step, topPicker, bottomPicker);

        var deleteButton = new Button
        {
            Text = loc["Common_Delete"],
            FontSize = 10,
            Padding = new Thickness(6, 0),
            MinimumHeightRequest = 34,
            HeightRequest = 34,
            MinimumWidthRequest = 44,
            BackgroundColor = Colors.Transparent,
            TextColor = DeleteColor,
            BorderColor = DeleteColor,
            BorderWidth = 1,
            CornerRadius = 8,
            VerticalOptions = LayoutOptions.Center
        };
        deleteButton.Clicked += async (_, _) => await ConfirmDeleteStepAsync(step);

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 4
        };
        header.Add(dragHandle, 0, 0);
        header.Add(numberLbl, 1, 0);
        header.Add(cloneButton, 2, 0);
        header.Add(swapButton, 3, 0);
        header.Add(deleteButton, 4, 0);

        // -------------------------- cuerpo: color arriba, color abajo y duración
        var body = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 10
        };
        body.Add(topColumn, 0, 0);
        body.Add(bottomColumn, 1, 0);
        body.Add(durationColumn, 2, 0);

        var content = new VerticalStackLayout { Spacing = 10 };
        content.Children.Add(header);
        content.Children.Add(body);

        var card = new Border
        {
            Padding = new Thickness(12),
            BackgroundColor = cardBackground,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = content,
            BindingContext = step
        };

        // Reordenar: mantener presionado y arrastrar (en Android inicia con pulsación larga).
        var drag = new DragGestureRecognizer { CanDrag = true };
        drag.DragStarting += (_, e) => StartStepDrag(step, e);
        drag.DropCompleted += (_, _) => ClearDragState();
        card.GestureRecognizers.Add(drag);

        var drop = new DropGestureRecognizer { AllowDrop = true };
        drop.DragOver += (_, e) => OnStepDragOver(card, e);
        drop.DragLeave += (_, _) => OnStepDragLeave(card);
        drop.Drop += (_, e) => OnStepDrop(card, e);
        card.GestureRecognizers.Add(drop);

        return card;
    }

    private void SwapStepColors(StepEditor step, ColorPicker topPicker, ColorPicker bottomPicker)
    {
        (step.Top, step.Bottom) = (step.Bottom, step.Top);
        topPicker.SelectedColor = step.Top;
        bottomPicker.SelectedColor = step.Bottom;
        RestartPreview();
    }

    /// <summary>Duplica un paso y coloca la copia justo después del paso original.</summary>
    private void CloneStep(StepEditor step)
    {
        int index = _steps.IndexOf(step);
        if (index < 0)
            return;

        var clone = new StepEditor
        {
            Top = step.Top,
            Bottom = step.Bottom,
            Units = step.Units
        };

        _steps.Insert(index + 1, clone);
        BuildStepsList();
        RestartPreview();
    }

    private async Task ConfirmDeleteStepAsync(StepEditor step)
    {
        int index = _steps.IndexOf(step);
        if (index < 0)
            return;

        var loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["Editor_DeleteStepTitle"],
            string.Format(CultureInfo.CurrentCulture, loc["Editor_DeleteStepMessage"], index + 1),
            loc["Common_Delete"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        _steps.Remove(step);
        BuildStepsList();
        RestartPreview();
    }

    private void OnAddStepClicked(object? sender, EventArgs e)
    {
        _steps.Add(new StepEditor());
        BuildStepsList();
        RestartPreview();

        Dispatcher.Dispatch(async () =>
        {
            if (StepsList.Children.LastOrDefault() is Border lastCard)
                await EditorScroll.ScrollToAsync(lastCard, ScrollToPosition.End, true);
        });
    }

    private static string FormatUnits(double units) =>
        units.ToString("0.##", CultureInfo.CurrentCulture) + "×";

    private string FormatMilliseconds(double units)
    {
        int milliseconds = Math.Max(1, (int)Math.Round(_baseStepMs * units, MidpointRounding.AwayFromZero));
        return milliseconds.ToString(CultureInfo.CurrentCulture) + " ms";
    }

    // -------------------------------------------------------------- arrastrar

    private void StartStepDrag(StepEditor step, DragStartingEventArgs e)
    {
        _draggedStep = step;
        e.Data.Text = "lights-step";
    }

    private void OnStepDragOver(Border card, DragEventArgs e)
    {
        if (_draggedStep is null ||
            card.BindingContext is not StepEditor target ||
            ReferenceEquals(_draggedStep, target))
        {
            return;
        }

        e.AcceptedOperation = DataPackageOperation.Copy;

        if (ReferenceEquals(_dragTargetCard, card))
            return;

        ResetDragHighlight();
        _dragTargetCard = card;
        card.Stroke = AppServices.Theme.Accent;
        card.StrokeThickness = 2;
    }

    private void OnStepDragLeave(Border card)
    {
        if (ReferenceEquals(_dragTargetCard, card))
            ResetDragHighlight();
    }

    private void OnStepDrop(Border card, DropEventArgs e)
    {
        e.Handled = true;

        StepEditor? dragged = _draggedStep;
        StepEditor? target = card.BindingContext as StepEditor;
        ClearDragState();

        if (dragged is null || target is null || ReferenceEquals(dragged, target))
            return;

        int from = _steps.IndexOf(dragged);
        int to = _steps.IndexOf(target);
        if (from < 0 || to < 0)
            return;

        _steps.RemoveAt(from);
        _steps.Insert(to, dragged);

        // La lista se reconstruye cuando el evento nativo de soltar ya terminó.
        Dispatcher.Dispatch(() =>
        {
            BuildStepsList();
            RestartPreview();
        });
    }

    private void ClearDragState()
    {
        _draggedStep = null;
        ResetDragHighlight();
    }

    private void ResetDragHighlight()
    {
        if (_dragTargetCard is null)
            return;

        _dragTargetCard.Stroke = AppServices.Theme.Border;
        _dragTargetCard.StrokeThickness = 1;
        _dragTargetCard = null;
    }

    // ------------------------------------------------------------ vista previa

    private void RestartPreview()
    {
        CancellationTokenSource? previous = _previewCts;
        _previewCts = new CancellationTokenSource();

        try
        {
            previous?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // La vista previa anterior ya había terminado.
        }

        previous?.Dispose();
        _ = RunPreviewAsync(_previewCts.Token);
    }

    private void StopPreview()
    {
        CancellationTokenSource? current = _previewCts;
        _previewCts = null;

        try
        {
            current?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // La vista previa ya había terminado.
        }

        current?.Dispose();
    }

    private async Task RunPreviewAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (_steps.Count == 0)
                {
                    PreviewTop.Color = Colors.Black;
                    PreviewBottom.Color = Colors.Black;
                    await Task.Delay(250, token);
                    continue;
                }

                foreach (StepEditor step in _steps.ToList())
                {
                    token.ThrowIfCancellationRequested();

                    PreviewTop.Color = step.Top;
                    PreviewBottom.Color = step.Bottom;

                    int duration = Math.Max(1, (int)Math.Round(
                        _baseStepMs * step.Units,
                        MidpointRounding.AwayFromZero));
                    await Task.Delay(duration, token);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Se reinició la vista previa o se salió de la pantalla.
        }
        catch
        {
            // Un fallo en la vista previa no debe afectar la edición.
        }
    }

    // ---------------------------------------------------------------- guardar

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var loc = AppServices.Loc;
        string name = (NameEntry.Text ?? string.Empty).Trim();

        if (name.Length == 0)
        {
            await DisplayAlertAsync(
                loc["Editor_NameRequiredTitle"],
                loc["Editor_NameRequired"],
                loc["Common_Accept"]);
            return;
        }

        if (_steps.Count == 0)
        {
            await DisplayAlertAsync(
                loc["Editor_StepsRequiredTitle"],
                loc["Editor_StepsRequired"],
                loc["Common_Accept"]);
            return;
        }

        var light = new CustomLight
        {
            Id = _editId,
            Name = name,
            Steps = _steps
                .Select(step => new EmergencyLightStep(
                    step.Top,
                    step.Bottom,
                    Math.Clamp(step.Units, EmergencyLightStep.MinUnits, EmergencyLightStep.MaxUnits)))
                .ToList()
        };

        CustomLightStore.Save(light);
        await Shell.Current.GoToAsync("..");
    }

    private async void OnDeleteLightClicked(object? sender, EventArgs e)
    {
        if (_editId <= 0)
            return;

        var loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["Editor_DeleteLightTitle"],
            loc["Editor_DeleteLightMessage"],
            loc["Common_Delete"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        CustomLightStore.Delete(_editId);
        _editId = 0;
        await Shell.Current.GoToAsync("..");
    }
}
