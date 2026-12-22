using System.Globalization;
using app.Controls;
using app.Models;
using app.Services;
using app.Ui;
using Microsoft.Maui.Controls.Shapes;

namespace app.Views;

/// <summary>
/// Pantalla para crear o editar un estrobo personalizado: vista previa de la
/// secuencia, nombre, pasos con estado encendido/apagado y duración en
/// milisegundos, clonar/eliminar pasos y reordenarlos manteniendo presionado
/// y arrastrando.
/// </summary>
public partial class StrobeEditorPage : ContentPage, IQueryAttributable
{
    private static readonly Color DeleteColor = Color.FromArgb("#E5484D");

    private sealed class StepEditor
    {
        public bool IsOn { get; set; } = true;

        public string DurationText { get; set; } =
            StrobeStep.DefaultDurationMs.ToString(CultureInfo.InvariantCulture);

        public bool TryGetDuration(out int durationMs) =>
            TryParseDuration(DurationText, out durationMs);
    }

    private readonly List<StepEditor> _steps = new();

    private int _editId;
    private bool _loaded;
    private bool _syncingColor;
    private Color _color = Colors.White;
    private ColorPicker? _colorPicker;

    private CancellationTokenSource? _previewCts;

    private StepEditor? _draggedStep;
    private Border? _dragTargetCard;

    public StrobeEditorPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        BuildColorPicker();
    }

    private void BuildColorPicker()
    {
        _colorPicker = new ColorPicker
        {
            SupportsAlpha = false,
            Title = AppServices.Loc["StrobeEditor_Color"],
            SelectedColor = _color
        };
        _colorPicker.SelectedColorChanged += OnColorChanged;
        ColorPickerHost.Children.Add(_colorPicker);
    }

    private void OnColorChanged(object? sender, SelectedColorChangedEventArgs e)
    {
        if (_syncingColor)
            return;

        _color = e.NewColor;
        RestartPreview();
    }

    private void SyncColorPicker()
    {
        if (_colorPicker is null)
            return;

        bool previous = _syncingColor;
        _syncingColor = true;
        try
        {
            if (!string.Equals(
                    ColorHex.ToHex(_colorPicker.SelectedColor),
                    ColorHex.ToHex(_color),
                    StringComparison.OrdinalIgnoreCase))
            {
                _colorPicker.SelectedColor = _color;
            }
        }
        finally
        {
            _syncingColor = previous;
        }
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

        if (!_loaded)
        {
            _loaded = true;
            LoadStrobe();
        }

        if (_colorPicker is not null)
        {
            _colorPicker.Title = AppServices.Loc["StrobeEditor_Color"];
            SyncColorPicker();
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

    private void LoadStrobe()
    {
        if (_editId > 0)
        {
            CustomStrobe? existing = CustomStrobeStore.Get(_editId);
            if (existing is null)
            {
                _editId = 0;
                return;
            }

            NameEntry.Text = existing.Name;
            _color = existing.Color;
            DeleteBtn.IsVisible = true;

            foreach (StrobeStep step in existing.Steps)
            {
                _steps.Add(new StepEditor
                {
                    IsOn = step.IsOn,
                    DurationText = Math.Clamp(
                        step.DurationMs,
                        StrobeStep.MinDurationMs,
                        StrobeStep.MaxDurationMs).ToString(CultureInfo.CurrentCulture)
                });
            }
        }

        // Un estrobo nuevo empieza con un paso para mostrar la vista previa de inmediato.
        if (_steps.Count == 0 && _editId <= 0)
            _steps.Add(new StepEditor());
    }

    // ------------------------------------------------------------------ pasos

    private static bool TryParseDuration(string? raw, out int durationMs)
    {
        durationMs = 0;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string text = raw.Trim();
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int value) &&
            !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return false;

        if (value < StrobeStep.MinDurationMs || value > StrobeStep.MaxDurationMs)
            return false;

        durationMs = value;
        return true;
    }

    private void BuildStepsList()
    {
        StepsList.Children.Clear();

        for (int index = 0; index < _steps.Count; index++)
            StepsList.Children.Add(BuildStepCard(_steps[index], index));

        EmptyStepsLbl.IsVisible = _steps.Count == 0;
        UpdatePreviewInfo();
    }

    private void UpdatePreviewInfo()
    {
        int totalMs = 0;
        foreach (StepEditor step in _steps)
        {
            if (step.TryGetDuration(out int durationMs))
                totalMs += durationMs;
        }

        PreviewInfoLbl.Text = string.Format(
            CultureInfo.CurrentCulture,
            AppServices.Loc["StrobeEditor_PreviewCycle"],
            totalMs);
    }

    private Border BuildStepCard(StepEditor step, int index)
    {
        LocalizationService loc = AppServices.Loc;
        Color cardBackground = AppServices.Theme.CardBackground;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

        // ------------------------------------------------- encabezado: orden y acciones
        var dragHandle = new Label
        {
            Text = "≡",
            FontSize = 20,
            TextColor = textSecondary,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(2, 0, 4, 0)
        };
        SemanticProperties.SetDescription(dragHandle, loc["StrobeEditor_ReorderHint"]);

        var numberLbl = new Label
        {
            Text = string.Format(CultureInfo.CurrentCulture, loc["StrobeEditor_StepNumber"], index + 1),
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
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 4
        };
        header.Add(dragHandle, 0, 0);
        header.Add(numberLbl, 1, 0);
        header.Add(cloneButton, 2, 0);
        header.Add(deleteButton, 3, 0);

        // ---------------------------------------- estado (encendido / apagado)
        var onButton = new Button
        {
            Text = loc["StrobeEditor_On"],
            FontSize = 11,
            Padding = new Thickness(4, 6),
            MinimumHeightRequest = 38,
            HeightRequest = 38
        };

        var offButton = new Button
        {
            Text = loc["StrobeEditor_Off"],
            FontSize = 11,
            Padding = new Thickness(4, 6),
            MinimumHeightRequest = 38,
            HeightRequest = 38
        };

        ChoiceButton.SetSelected(onButton, step.IsOn);
        ChoiceButton.SetSelected(offButton, !step.IsOn);

        void ApplyState()
        {
            ChoiceButton.SetSelected(onButton, step.IsOn);
            ChoiceButton.SetSelected(offButton, !step.IsOn);
            RestartPreview();
        }

        onButton.Clicked += (_, _) =>
        {
            step.IsOn = true;
            ApplyState();
        };

        offButton.Clicked += (_, _) =>
        {
            step.IsOn = false;
            ApplyState();
        };

        var stateButtons = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 6
        };
        stateButtons.Add(onButton, 0, 0);
        stateButtons.Add(offButton, 1, 0);

        var stateColumn = new VerticalStackLayout { Spacing = 4 };
        stateColumn.Children.Add(new Label
        {
            Text = loc["StrobeEditor_State"],
            FontSize = 10,
            TextColor = textSecondary
        });
        stateColumn.Children.Add(stateButtons);

        // ---------------------------------------------------------- duración
        var durationEntry = new Entry
        {
            Text = step.DurationText,
            WidthRequest = 96,
            MinimumHeightRequest = 38,
            HeightRequest = 38,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.End,
            Keyboard = Keyboard.Numeric,
            ReturnType = ReturnType.Done
        };

        void CommitDuration()
        {
            if (TryParseDuration(durationEntry.Text, out int durationMs))
            {
                string formatted = durationMs.ToString(CultureInfo.CurrentCulture);
                step.DurationText = formatted;
                if (!string.Equals(durationEntry.Text, formatted, StringComparison.Ordinal))
                    durationEntry.Text = formatted;
            }
            else
            {
                step.DurationText = durationEntry.Text ?? string.Empty;
            }

            UpdatePreviewInfo();
            RestartPreview();
        }

        durationEntry.TextChanged += (_, _) =>
        {
            step.DurationText = durationEntry.Text ?? string.Empty;
            UpdatePreviewInfo();
        };
        durationEntry.Completed += (_, _) => CommitDuration();
        durationEntry.Unfocused += (_, _) => CommitDuration();

        var durationBorder = new Border
        {
            Padding = new Thickness(4, 0),
            BackgroundColor = AppServices.Theme.InputBackground,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Content = durationEntry
        };

        var durationColumn = new VerticalStackLayout
        {
            Spacing = 4,
            WidthRequest = 112
        };
        durationColumn.Children.Add(new Label
        {
            Text = loc["StrobeEditor_DurationMs"],
            FontSize = 10,
            TextColor = textSecondary,
            HorizontalTextAlignment = TextAlignment.Center
        });
        durationColumn.Children.Add(durationBorder);

        var body = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 10
        };
        body.Add(stateColumn, 0, 0);
        body.Add(durationColumn, 1, 0);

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

    /// <summary>Duplica un paso y coloca la copia justo después del paso original.</summary>
    private void CloneStep(StepEditor step)
    {
        int index = _steps.IndexOf(step);
        if (index < 0)
            return;

        var clone = new StepEditor
        {
            IsOn = step.IsOn,
            DurationText = step.DurationText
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

        LocalizationService loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["StrobeEditor_DeleteStepTitle"],
            string.Format(CultureInfo.CurrentCulture, loc["StrobeEditor_DeleteStepMessage"], index + 1),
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

    // -------------------------------------------------------------- arrastrar

    private void StartStepDrag(StepEditor step, DragStartingEventArgs e)
    {
        _draggedStep = step;
        e.Data.Text = "strobe-step";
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
                    PreviewLight.Color = Colors.Black;
                    await Task.Delay(250, token);
                    continue;
                }

                foreach (StepEditor step in _steps.ToList())
                {
                    token.ThrowIfCancellationRequested();

                    PreviewLight.Color = step.IsOn ? _color : Colors.Black;
                    int duration = step.TryGetDuration(out int durationMs)
                        ? durationMs
                        : StrobeStep.DefaultDurationMs;
                    await Task.Delay(Math.Max(1, duration), token);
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
        LocalizationService loc = AppServices.Loc;
        string name = (NameEntry.Text ?? string.Empty).Trim();

        if (name.Length == 0)
        {
            await DisplayAlertAsync(
                loc["StrobeEditor_NameRequiredTitle"],
                loc["StrobeEditor_NameRequired"],
                loc["Common_Accept"]);
            return;
        }

        if (_steps.Count == 0)
        {
            await DisplayAlertAsync(
                loc["StrobeEditor_StepsRequiredTitle"],
                loc["StrobeEditor_StepsRequired"],
                loc["Common_Accept"]);
            return;
        }

        var parsedSteps = new List<StrobeStep>(_steps.Count);
        foreach (StepEditor step in _steps)
        {
            if (!step.TryGetDuration(out int durationMs))
            {
                await DisplayAlertAsync(
                    loc["StrobeEditor_InvalidDurationTitle"],
                    string.Format(
                        CultureInfo.CurrentCulture,
                        loc["StrobeEditor_InvalidDuration"],
                        StrobeStep.MinDurationMs,
                        StrobeStep.MaxDurationMs),
                    loc["Common_Accept"]);
                return;
            }

            parsedSteps.Add(new StrobeStep(step.IsOn, durationMs));
        }

        var strobe = new CustomStrobe
        {
            Id = _editId,
            Name = name,
            Color = _color,
            Steps = parsedSteps
        };

        CustomStrobeStore.Save(strobe);
        await Shell.Current.GoToAsync("..");
    }

    private async void OnDeleteStrobeClicked(object? sender, EventArgs e)
    {
        if (_editId <= 0)
            return;

        LocalizationService loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["StrobeEditor_DeleteStrobeTitle"],
            loc["StrobeEditor_DeleteStrobeMessage"],
            loc["Common_Delete"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        CustomStrobeStore.Delete(_editId);
        _editId = 0;
        await Shell.Current.GoToAsync("..");
    }
}
