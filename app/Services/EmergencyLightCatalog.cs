using app.Models;

namespace app.Services;

/// <summary>
/// Catálogo de tipos de luz de emergencia disponibles.
/// Para agregar uno nuevo basta con añadir otro <see cref="EmergencyLightPattern"/>
/// a <see cref="All"/> y sus textos en los archivos .resx de ambos idiomas; la
/// pantalla lo muestra en la lista y lo reproduce automáticamente a pantalla completa.
/// </summary>
public static class EmergencyLightCatalog
{
    private static readonly Color Red = Color.FromArgb("#FF2D2D");
    private static readonly Color Blue = Color.FromArgb("#1E6BFF");
    private static readonly Color White = Colors.White;
    private static readonly Color Amber = Color.FromArgb("#FFB000");

    public static IReadOnlyList<EmergencyLightPattern> All { get; } = new List<EmergencyLightPattern>
    {
        new(
            Id: "police",
            NameKey: "Lights_Police",
            DescriptionKey: "Lights_Police_Desc",
            Steps: new[]
            {
                new EmergencyLightStep(Red, Blue, 1.2),
                new EmergencyLightStep(null, null, 0.4),
                new EmergencyLightStep(Red, Blue, 1.2),
                new EmergencyLightStep(null, null, 1),
                new EmergencyLightStep(Blue, Red, 1.2),
                new EmergencyLightStep(null, null, 0.4),
                new EmergencyLightStep(Blue, Red, 1.2),
                new EmergencyLightStep(null, null, 1)
            }),

        new(
            Id: "ambulance",
            NameKey: "Lights_Ambulance",
            DescriptionKey: "Lights_Ambulance_Desc",
            Steps: new[]
            {
                new EmergencyLightStep(Red, White, 1),
                new EmergencyLightStep(null, null, 0.5),
                new EmergencyLightStep(White, Red, 1),
                new EmergencyLightStep(null, null, 1)
            }),

        new(
            Id: "fire-truck",
            NameKey: "Lights_FireTruck",
            DescriptionKey: "Lights_FireTruck_Desc",
            Steps: new[]
            {
                new EmergencyLightStep(Red, Red, 0.8),
                new EmergencyLightStep(null, null, 0.4),
                new EmergencyLightStep(Red, Red, 0.8),
                new EmergencyLightStep(null, null, 0.8),
                new EmergencyLightStep(White, White, 0.6),
                new EmergencyLightStep(null, null, 1.2)
            }),

        new(
            Id: "warning",
            NameKey: "Lights_Warning",
            DescriptionKey: "Lights_Warning_Desc",
            Steps: new[]
            {
                new EmergencyLightStep(Amber, null, 1),
                new EmergencyLightStep(null, null, 0.3),
                new EmergencyLightStep(null, Amber, 1),
                new EmergencyLightStep(null, null, 1)
            })
    };
}
