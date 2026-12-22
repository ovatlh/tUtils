using System.Globalization;
using app.Controls;
using app.Models;
using app.Services;
using Microsoft.Maui.Controls.Shapes;

namespace app.Views;

/// <summary>
/// Pantalla para crear o editar una luz personalizada de cuadrícula: tamaño de
/// la cuadrícula (columnas y filas), separación entre celdas, nombre, secuencia
/// de pasos con el color de cada celda (con <see cref="ColorPicker"/>), duración
/// relativa de cada paso, vista previa animada, clonado, eliminación con
/// confirmación y reordenamiento de pasos manteniendo presionado y arrastrando.
/// </summary>
public partial class GridLightEditorPage : ContentPage, IQueryAttributable
{
    private static readonly Color DefaultRed = Color.FromArgb("#FF2D2D");
    private static readonly Color DefaultAmber = Color.FromArgb("#FFB000");
    private static readonly Color DefaultGreen = Color.FromArgb("#34C759");
    private static readonly Color DeleteColor = Color.FromArgb("#E5484D");

    private const int MaxEditableColumns = 4;
    private const double PreviewMaxGap = 32;

    private sealed class StepEditor
    {
        public Color[] Cells { get; set; } = Array.Empty<Color>();

        public double Units { get; set; } = GridLightStep.DefaultUnits;
    }

    private readonly List<StepEditor> _steps = new();

    private int _editId;
    private bool _loaded;
    private bool _syncingGrid;
    private double _baseStepMs = GridLightSettings.DefaultStepMilliseconds;
    private int _columns = GridLightLimits.MinColumns;
    private int _rows = 3;
    private double _gap = GridLightLimits.DefaultGap;

    private BoxView[]? _previewCells;
    private CancellationTokenSource? _previewCts;

    private StepEditor? _draggedStep;
    private Border? _dragTargetCard;

    public GridLightEditorPage()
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

        _baseStepMs = GridLightSettings.LoadStepMilliseconds();

        if (!_loaded)
        {
            _loaded = true;
            LoadLight();
            SyncGridControls();
            RebuildPreviewGrid();
        }
        else
        {
            SyncGridControls();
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
            CustomGridLight? existing = GridLightStore.Get(_editId);
            if (existing is null)
            {
                _editId = 0;
                _steps.Clear();
                CreateNewLight();
                return;
            }

            NameEntry.Text = existing.Name;
            DeleteBtn.IsVisible = true;

            _columns = Math.Clamp(existing.Columns, GridLightLimits.MinColumns, GridLightLimits.MaxColumns);
            _rows = Math.Clamp(existing.Rows, GridLightLimits.MinRows, GridLightLimits.MaxRows);
            _gap = Math.Clamp(existing.Gap, GridLightLimits.MinGap, GridLightLimits.MaxGap);

            int cellCount = _columns * _rows;
            foreach (GridLightStep step in existing.Steps)
            {
                _steps.Add(new StepEditor
                {
                    Cells = NormalizeCells(step.Cells, cellCount),
                    Units = Math.Clamp(step.Units, GridLightStep.MinUnits, GridLightStep.MaxUnits)
                });
            }

            return;
        }

        _steps.Clear();
        CreateNewLight();
    }

    /// <summary>Valores iniciales de una luz nueva: cuadrícula de 1 × 3 tipo semáforo.</summary>
    private void CreateNewLight()
    {
        _columns = 1;
        _rows = 3;
        _gap = GridLightLimits.DefaultGap;
        _steps.Add(new StepEditor
        {
            Cells = new[] { DefaultRed, DefaultAmber, DefaultGreen },
            Units = GridLightStep.DefaultUnits
        });
    }

    private static Color[] NormalizeCells(IReadOnlyList<Color> cells, int count)
    {
        var result = new Color[count];
        Array.Fill(result, Colors.Black);

        for (int i = 0; i < count && i < cells.Count; i++)
            result[i] = cells[i];

        return result;
    }

    private Color[] CreateBlackCells()
    {
        var cells = new Color[_columns * _rows];
        Array.Fill(cells, Colors.Black);
        return cells;
    }

    // -------------------------------------------------- cuadrícula y separación

    private void SyncGridControls()
    {
        bool previous = _syncingGrid;
        _syncingGrid = true;
        try
        {
            ColumnsStepper.Minimum = GridLightLimits.MinColumns;
            ColumnsStepper.Maximum = GridLightLimits.MaxColumns;
            RowsStepper.Minimum = GridLightLimits.MinRows;
            RowsStepper.Maximum = GridLightLimits.MaxRows;

            ColumnsStepper.Value = _columns;
            RowsStepper.Value = _rows;
            ColumnsValueLbl.Text = _columns.ToString(CultureInfo.CurrentCulture);
            RowsValueLbl.Text = _rows.ToString(CultureInfo.CurrentCulture);

            string gapText = FormatGap(_gap);
            if (!string.Equals(GapEntry.Text, gapText, StringComparison.Ordinal))
                GapEntry.Text = gapText;

            GapErrorLbl.IsVisible = false;
        }
        finally
        {
            _syncingGrid = previous;
        }
    }

    private void OnColumnsChanged(object? sender, ValueChangedEventArgs e)
    {
        if (!_loaded || _syncingGrid)
            return;

        int columns = Math.Clamp(
            (int)Math.Round(e.NewValue),
            GridLightLimits.MinColumns,
            GridLightLimits.MaxColumns);

        if (columns == _columns)
            return;

        ResizeGrid(columns, _rows);
    }

    private void OnRowsChanged(object? sender, ValueChangedEventArgs e)
    {
        if (!_loaded || _syncingGrid)
            return;

        int rows = Math.Clamp(
            (int)Math.Round(e.NewValue),
            GridLightLimits.MinRows,
            GridLightLimits.MaxRows);

        if (rows == _rows)
            return;

        ResizeGrid(_columns, rows);
    }

    /// <summary>
    /// Cambia el tamaño de la cuadrícula conservando el color de cada celda en
    /// su misma fila y columna cuando sigue existiendo.
    /// </summary>
    private void ResizeGrid(int columns, int rows)
    {
        columns = Math.Clamp(columns, GridLightLimits.MinColumns, GridLightLimits.MaxColumns);
        rows = Math.Clamp(rows, GridLightLimits.MinRows, GridLightLimits.MaxRows);

        if (columns == _columns && rows == _rows)
        {
            SyncGridControls();
            return;
        }

        int oldColumns = _columns;
        int newCount = columns * rows;

        foreach (StepEditor step in _steps)
        {
            var resized = new Color[newCount];
            Array.Fill(resized, Colors.Black);

            for (int oldIndex = 0; oldIndex < step.Cells.Length; oldIndex++)
            {
                int oldRow = oldIndex / oldColumns;
                int oldColumn = oldIndex % oldColumns;

                if (oldColumn < columns && oldRow < rows)
                    resized[oldRow * columns + oldColumn] = step.Cells[oldIndex];
            }

            step.Cells = resized;
        }

        _columns = columns;
        _rows = rows;

        SyncGridControls();
        RebuildPreviewGrid();
        BuildStepsList();
        RestartPreview();
    }

    private static bool TryParseGap(string? raw, out double gap)
    {
        gap = 0;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string text = raw.Trim();
        const NumberStyles styles = NumberStyles.Float;

        if (!double.TryParse(text, styles, CultureInfo.CurrentCulture, out double parsed) &&
            !double.TryParse(text.Replace(',', '.'), styles, CultureInfo.InvariantCulture, out parsed))
            return false;

        if (double.IsNaN(parsed) || double.IsInfinity(parsed))
            return false;

        if (parsed < GridLightLimits.MinGap || parsed > GridLightLimits.MaxGap)
            return false;

        gap = parsed;
        return true;
    }

    private static string FormatGap(double gap) =>
        gap.ToString("0.##", CultureInfo.CurrentCulture);

    private void OnGapTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_loaded || _syncingGrid)
            return;

        if (TryParseGap(GapEntry.Text, out double gap))
        {
            _gap = gap;
            GapErrorLbl.IsVisible = false;
            UpdatePreviewSpacing();
            RestartPreview();
        }
    }

    private void OnGapCompleted(object? sender, EventArgs e) => CommitGapEntry();

    private void OnGapUnfocused(object? sender, FocusEventArgs e) => CommitGapEntry();

    private void CommitGapEntry()
    {
        if (!_loaded || _syncingGrid)
            return;

        if (TryParseGap(GapEntry.Text, out double gap))
        {
            _gap = gap;
            SyncGridControls();
            UpdatePreviewSpacing();
            RestartPreview();
        }
        else
        {
            GapErrorLbl.Text = string.Format(
                CultureInfo.CurrentCulture,
                AppServices.Loc["GridEditor_InvalidGap"],
                GridLightLimits.MinGap,
                GridLightLimits.MaxGap);
            GapErrorLbl.IsVisible = true;
        }
    }

    private static double PreviewSpacing(double gap) =>
        double.IsNaN(gap) || double.IsInfinity(gap)
            ? 0
            : Math.Clamp(gap, 0, PreviewMaxGap);

    private void UpdatePreviewSpacing()
    {
        double spacing = PreviewSpacing(_gap);
        PreviewGrid.RowSpacing = spacing;
        PreviewGrid.ColumnSpacing = spacing;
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
            _baseStepMs.ToString("0.###", CultureInfo.CurrentCulture));
    }

    private Border BuildStepCard(StepEditor step, int index)
    {
        LocalizationService loc = AppServices.Loc;
        Color cardBackground = AppServices.Theme.CardBackground;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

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

        // ------------------------------------------------------------ duración
        var durationValueLbl = new Label
        {
            Text = FormatUnits(step.Units),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold
        };

        var durationMsLbl = new Label
        {
            Text = FormatMilliseconds(step.Units),
            FontSize = 10,
            TextColor = textSecondary
        };

        var stepper = new Stepper
        {
            Minimum = GridLightStep.MinUnits,
            Maximum = GridLightStep.MaxUnits,
            Increment = GridLightStep.UnitsIncrement,
            Value = step.Units,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center
        };

        stepper.ValueChanged += (_, e) =>
        {
            step.Units = Math.Round(
                Math.Clamp(e.NewValue, GridLightStep.MinUnits, GridLightStep.MaxUnits),
                2);
            durationValueLbl.Text = FormatUnits(step.Units);
            durationMsLbl.Text = FormatMilliseconds(step.Units);
            RestartPreview();
        };

        var durationInfo = new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center
        };
        durationInfo.Children.Add(new Label
        {
            Text = loc["Editor_Duration"],
            FontSize = 10,
            TextColor = textSecondary
        });
        durationInfo.Children.Add(durationValueLbl);
        durationInfo.Children.Add(durationMsLbl);

        var durationRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 10
        };
        durationRow.Add(durationInfo, 0, 0);
        durationRow.Add(stepper, 1, 0);

        // ------------------------------------------ color de cada celda del paso
        int editColumns = Math.Min(_columns, MaxEditableColumns);
        int rowCount = Math.Max(1, (int)Math.Ceiling(step.Cells.Length / (double)editColumns));

        var cellsGrid = new Grid
        {
            ColumnSpacing = 6,
            RowSpacing = 8
        };

        for (int c = 0; c < editColumns; c++)
            cellsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int r = 0; r < rowCount; r++)
            cellsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (int cellIndex = 0; cellIndex < step.Cells.Length; cellIndex++)
        {
            int gridRow = cellIndex / editColumns;
            int gridColumn = cellIndex % editColumns;
            int row = cellIndex / _columns;
            int column = cellIndex % _columns;
            int capturedIndex = cellIndex;

            var picker = new ColorPicker
            {
                SelectedColor = step.Cells[capturedIndex],
                SupportsAlpha = false,
                Title = string.Format(
                    CultureInfo.CurrentCulture,
                    loc["GridEditor_CellColorTitle"],
                    row + 1,
                    column + 1)
            };

            picker.SelectedColorChanged += (_, e) =>
            {
                if (capturedIndex < step.Cells.Length)
                    step.Cells[capturedIndex] = e.NewColor;

                RestartPreview();
            };

            var cellStack = new VerticalStackLayout { Spacing = 2 };
            cellStack.Children.Add(new Label
            {
                Text = string.Format(
                    CultureInfo.CurrentCulture,
                    loc["GridEditor_CellLabel"],
                    row + 1,
                    column + 1),
                FontSize = 9,
                TextColor = textSecondary,
                HorizontalTextAlignment = TextAlignment.Center
            });
            cellStack.Children.Add(picker);

            cellsGrid.Add(cellStack, gridColumn, gridRow);
        }

        var cellsSection = new VerticalStackLayout { Spacing = 4 };
        cellsSection.Children.Add(new Label
        {
            Text = loc["GridEditor_Cells"],
            FontSize = 10,
            TextColor = textSecondary
        });
        cellsSection.Children.Add(cellsGrid);

        var content = new VerticalStackLayout { Spacing = 10 };
        content.Children.Add(header);
        content.Children.Add(durationRow);
        content.Children.Add(cellsSection);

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

    private static string FormatUnits(double units) =>
        units.ToString("0.##", CultureInfo.CurrentCulture) + "×";

    private string FormatMilliseconds(double units)
    {
        double raw = _baseStepMs * units;
        int milliseconds = double.IsNaN(raw) || double.IsInfinity(raw) || raw >= int.MaxValue
            ? int.MaxValue
            : Math.Max(1, (int)Math.Round(raw, MidpointRounding.AwayFromZero));
        return milliseconds.ToString(CultureInfo.CurrentCulture) + " ms";
    }

    /// <summary>Duplica un paso (con los mismos colores y duración) justo después del original.</summary>
    private void CloneStep(StepEditor step)
    {
        int index = _steps.IndexOf(step);
        if (index < 0)
            return;

        var clone = new StepEditor
        {
            Cells = step.Cells.ToArray(),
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
        _steps.Add(new StepEditor
        {
            Cells = CreateBlackCells(),
            Units = GridLightStep.DefaultUnits
        });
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
        e.Data.Text = "gridlight-step";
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

    private void RebuildPreviewGrid()
    {
        PreviewGrid.Children.Clear();
        PreviewGrid.RowDefinitions.Clear();
        PreviewGrid.ColumnDefinitions.Clear();

        for (int r = 0; r < _rows; r++)
            PreviewGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        for (int c = 0; c < _columns; c++)
            PreviewGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        UpdatePreviewSpacing();

        _previewCells = new BoxView[_columns * _rows];

        for (int r = 0; r < _rows; r++)
        {
            for (int c = 0; c < _columns; c++)
            {
                var cell = new BoxView { Color = Colors.Black };
                PreviewGrid.Add(cell, c, r);
                _previewCells[r * _columns + c] = cell;
            }
        }
    }

    private void ApplyPreviewStep(IReadOnlyList<Color> cells)
    {
        if (_previewCells is null)
            return;

        for (int i = 0; i < _previewCells.Length; i++)
            _previewCells[i].Color = i < cells.Count ? cells[i] : Colors.Black;
    }

    private void ClearPreview()
    {
        if (_previewCells is null)
            return;

        foreach (BoxView cell in _previewCells)
            cell.Color = Colors.Black;
    }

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
                    ClearPreview();
                    await Task.Delay(250, token);
                    continue;
                }

                foreach (StepEditor step in _steps.ToList())
                {
                    token.ThrowIfCancellationRequested();

                    ApplyPreviewStep(step.Cells);

                    int duration = ScaleDuration(_baseStepMs, step.Units);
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

    private static int ScaleDuration(double baseStepMs, double units)
    {
        double raw = baseStepMs * units;
        if (double.IsNaN(raw) || double.IsInfinity(raw) || raw >= int.MaxValue)
            return int.MaxValue;
        if (raw <= 1)
            return 1;

        return (int)Math.Round(raw, MidpointRounding.AwayFromZero);
    }

    // ---------------------------------------------------------------- guardar

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        LocalizationService loc = AppServices.Loc;
        string name = (NameEntry.Text ?? string.Empty).Trim();

        if (name.Length == 0)
        {
            await DisplayAlertAsync(
                loc["Editor_NameRequiredTitle"],
                loc["Editor_NameRequired"],
                loc["Common_Accept"]);
            return;
        }

        if (!TryParseGap(GapEntry.Text, out double gap))
        {
            string gapMessage = string.Format(
                CultureInfo.CurrentCulture,
                loc["GridEditor_InvalidGap"],
                GridLightLimits.MinGap,
                GridLightLimits.MaxGap);

            GapErrorLbl.Text = gapMessage;
            GapErrorLbl.IsVisible = true;

            await DisplayAlertAsync(
                loc["GridEditor_InvalidGapTitle"],
                gapMessage,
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

        _gap = gap;

        var light = new CustomGridLight
        {
            Id = _editId,
            Name = name,
            Columns = _columns,
            Rows = _rows,
            Gap = gap,
            Steps = _steps
                .Select(step => new GridLightStep(
                    NormalizeCells(step.Cells, _columns * _rows),
                    Math.Clamp(step.Units, GridLightStep.MinUnits, GridLightStep.MaxUnits)))
                .ToList()
        };

        GridLightStore.Save(light);
        await Shell.Current.GoToAsync("..");
    }

    private async void OnDeleteLightClicked(object? sender, EventArgs e)
    {
        if (_editId <= 0)
            return;

        LocalizationService loc = AppServices.Loc;
        bool confirmed = await DisplayAlertAsync(
            loc["Editor_DeleteLightTitle"],
            loc["Editor_DeleteLightMessage"],
            loc["Common_Delete"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        GridLightStore.Delete(_editId);
        _editId = 0;
        await Shell.Current.GoToAsync("..");
    }
}
