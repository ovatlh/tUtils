using app.Models;

namespace app.Services;

/// <summary>
/// Catálogo de luces personalizadas predefinidas. Para agregar una nueva basta
/// con añadir otro <see cref="GridLightPattern"/> a <see cref="All"/> y sus
/// textos en los archivos .resx de ambos idiomas.
/// </summary>
public static class GridLightCatalog
{
    private static readonly Color Red = Color.FromArgb("#FF2D2D");
    private static readonly Color Amber = Color.FromArgb("#FFB000");
    private static readonly Color Green = Color.FromArgb("#34C759");
    private static readonly Color Off = Colors.Black;

    public static IReadOnlyList<GridLightPattern> All { get; } = new List<GridLightPattern>
    {
        new(
            Id: "traffic-light",
            NameKey: "CustomLights_TrafficLight",
            DescriptionKey: "CustomLights_TrafficLight_Desc",
            Columns: 1,
            Rows: 3,
            Gap: 10,
            Steps: new[]
            {
                // Rojo encendido (fila superior).
                new GridLightStep(new[] { Red, Off, Off }, 4),
                // Ámbar encendido (fila central).
                new GridLightStep(new[] { Off, Amber, Off }, 1),
                // Verde encendido (fila inferior).
                new GridLightStep(new[] { Off, Off, Green }, 4),
                // Ámbar encendido antes de volver al rojo.
                new GridLightStep(new[] { Off, Amber, Off }, 1)
            })
    };
}
