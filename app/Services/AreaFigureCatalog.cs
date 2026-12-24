using app.Models;

namespace app.Services;

/// <summary>
/// Catálogo de figuras de la calculadora de áreas. Para agregar una figura
/// nueva basta con añadir otra entrada a <see cref="All"/> con sus medidas, su
/// cálculo y su dibujo, además de sus textos en los archivos .resx de ambos
/// idiomas. Los dibujos de cada figura están en
/// <c>AreaFigureCatalog.Drawing.cs</c>.
/// </summary>
public static partial class AreaFigureCatalog
{
    public static IReadOnlyList<AreaFigure> All { get; } = new List<AreaFigure>
    {
        new(
            Id: "rectangle",
            NameKey: "Area_Figure_Rectangle",
            Formula: "A = b × h",
            Parameters: new[]
            {
                new AreaParameter("base", "Area_Base", "b"),
                new AreaParameter("height", "Area_Height", "h")
            },
            Calculate: v => v["base"] * v["height"],
            Draw: DrawRectangle),

        new(
            Id: "triangle",
            NameKey: "Area_Figure_Triangle",
            Formula: "A = (b × h) ÷ 2",
            Parameters: new[]
            {
                new AreaParameter("base", "Area_Base", "b"),
                new AreaParameter("height", "Area_Height", "h")
            },
            Calculate: v => (v["base"] * v["height"]) / 2d,
            Draw: DrawTriangle),

        new(
            Id: "trapezoid",
            NameKey: "Area_Figure_Trapezoid",
            Formula: "A = ((B + b) × h) ÷ 2",
            Parameters: new[]
            {
                new AreaParameter("majorBase", "Area_MajorBase", "B"),
                new AreaParameter("minorBase", "Area_MinorBase", "b"),
                new AreaParameter("height", "Area_Height", "h")
            },
            Calculate: v => ((v["majorBase"] + v["minorBase"]) * v["height"]) / 2d,
            Draw: DrawTrapezoid),

        new(
            Id: "circle",
            NameKey: "Area_Figure_Circle",
            Formula: "A = π × r²",
            Parameters: new[]
            {
                new AreaParameter("radius", "Area_Radius", "r")
            },
            Calculate: v => Math.PI * v["radius"] * v["radius"],
            Draw: DrawCircle),

        new(
            Id: "sector",
            NameKey: "Area_Figure_Sector",
            Formula: "A = (θ ÷ 360) × π × r²",
            Parameters: new[]
            {
                new AreaParameter("radius", "Area_Radius", "r"),
                new AreaParameter("angle", "Area_Angle", "θ")
            },
            Calculate: v => (v["angle"] / 360d) * Math.PI * v["radius"] * v["radius"],
            Draw: DrawSector,
            Validate: ValidateSector),

        new(
            Id: "ellipse",
            NameKey: "Area_Figure_Ellipse",
            Formula: "A = π × a × b",
            Parameters: new[]
            {
                new AreaParameter("semiMajor", "Area_SemiMajorAxis", "a"),
                new AreaParameter("semiMinor", "Area_SemiMinorAxis", "b")
            },
            Calculate: v => Math.PI * v["semiMajor"] * v["semiMinor"],
            Draw: DrawEllipse),

        new(
            Id: "parallelogram",
            NameKey: "Area_Figure_Parallelogram",
            Formula: "A = b × h",
            Parameters: new[]
            {
                new AreaParameter("base", "Area_Base", "b"),
                new AreaParameter("height", "Area_Height", "h")
            },
            Calculate: v => v["base"] * v["height"],
            Draw: DrawParallelogram),

        new(
            Id: "cube",
            NameKey: "Area_Figure_Cube",
            Formula: "A = 2 × (L × W + L × D + W × D)",
            Parameters: new[]
            {
                new AreaParameter("length", "Area_Length", "L"),
                new AreaParameter("width", "Area_Width", "W"),
                new AreaParameter("depth", "Area_Depth", "D")
            },
            Calculate: v => 2d * (
                v["length"] * v["width"] +
                v["length"] * v["depth"] +
                v["width"] * v["depth"]),
            Draw: DrawCube,
            VolumeFormula: "V = L × W × D",
            CalculateVolume: v => v["length"] * v["width"] * v["depth"]),

        new(
            Id: "cone",
            NameKey: "Area_Figure_Cone",
            Formula: "A = π × r × (r + √(r² + h²))",
            Parameters: new[]
            {
                new AreaParameter("radius", "Area_Radius", "r"),
                new AreaParameter("height", "Area_Height", "h")
            },
            Calculate: v =>
            {
                double r = v["radius"];
                double h = v["height"];
                double slant = Math.Sqrt(r * r + h * h);
                return Math.PI * r * (r + slant);
            },
            Draw: DrawCone,
            VolumeFormula: "V = (π × r² × h) ÷ 3",
            CalculateVolume: v => Math.PI * v["radius"] * v["radius"] * v["height"] / 3d),

        new(
            Id: "sphere",
            NameKey: "Area_Figure_Sphere",
            Formula: "A = 4 × π × r²",
            Parameters: new[]
            {
                new AreaParameter("radius", "Area_Radius", "r")
            },
            Calculate: v => 4d * Math.PI * v["radius"] * v["radius"],
            Draw: DrawSphere,
            VolumeFormula: "V = (4 ÷ 3) × π × r³",
            CalculateVolume: v => (4d / 3d) * Math.PI * v["radius"] * v["radius"] * v["radius"])
    };

    private static string? ValidateSector(IReadOnlyDictionary<string, double> values) =>
        values.TryGetValue("angle", out double angle) && angle > 360d
            ? "Area_AngleRange"
            : null;
}
