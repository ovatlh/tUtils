using app.Models;

namespace app.Services;

/// <summary>
/// Catálogo de estrobos predefinidos. Para agregar uno nuevo basta con añadir
/// otro <see cref="StrobePattern"/> a <see cref="All"/> y sus textos en los
/// archivos .resx de ambos idiomas.
/// </summary>
public static class StrobeCatalog
{
    public static IReadOnlyList<StrobePattern> All { get; } = new List<StrobePattern>
    {
        new(
            Id: "flash",
            NameKey: "Strobe_PresetFlash",
            DescriptionKey: "Strobe_PresetFlash_Desc",
            Steps: new[]
            {
                new StrobeStep(true, 80),
                new StrobeStep(false, 920)
            }),

        new(
            Id: "fast",
            NameKey: "Strobe_PresetFast",
            DescriptionKey: "Strobe_PresetFast_Desc",
            Steps: new[]
            {
                new StrobeStep(true, 50),
                new StrobeStep(false, 50)
            }),

        new(
            Id: "double",
            NameKey: "Strobe_PresetDouble",
            DescriptionKey: "Strobe_PresetDouble_Desc",
            Steps: new[]
            {
                new StrobeStep(true, 70),
                new StrobeStep(false, 90),
                new StrobeStep(true, 70),
                new StrobeStep(false, 770)
            }),

        new(
            Id: "pulse",
            NameKey: "Strobe_PresetPulse",
            DescriptionKey: "Strobe_PresetPulse_Desc",
            Steps: new[]
            {
                new StrobeStep(true, 350),
                new StrobeStep(false, 650)
            })
    };
}
