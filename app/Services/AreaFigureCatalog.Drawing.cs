using app.Models;
using Microsoft.Maui.Graphics;

namespace app.Services;

public static partial class AreaFigureCatalog
{
    // ----------------------------------------------------------------- rectángulo

    private static void DrawRectangle(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float left = 76f;
        const float top = 48f;
        const float right = 264f;
        const float bottom = 160f;

        FillShape(canvas, ctx, c =>
            c.FillRectangle(left, top, right - left, bottom - top));
        StrokeShape(canvas, ctx, c =>
            c.DrawRectangle(left, top, right - left, bottom - top));

        DrawGuide(canvas, ctx, left, bottom, left, 180f);
        DrawGuide(canvas, ctx, right, bottom, right, 180f);
        DrawDimension(canvas, ctx, left, 180f, right, 180f, Symbol(ctx, "base"), 170f, 198f);

        DrawGuide(canvas, ctx, left, top, 52f, top);
        DrawGuide(canvas, ctx, left, bottom, 52f, bottom);
        DrawDimension(canvas, ctx, 52f, top, 52f, bottom, Symbol(ctx, "height"), 32f, 104f);
    }

    // ----------------------------------------------------------------- triángulo

    private static void DrawTriangle(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float apexX = 170f;
        const float apexY = 42f;
        const float baseY = 162f;
        const float leftX = 55f;
        const float rightX = 285f;

        var path = new PathF();
        path.MoveTo(apexX, apexY);
        path.LineTo(leftX, baseY);
        path.LineTo(rightX, baseY);
        path.Close();

        FillPath(canvas, ctx, path);
        StrokePath(canvas, ctx, path);

        // Altura: guía discontinua desde el vértice hasta la base y cota al lado.
        DrawGuide(canvas, ctx, apexX, apexY, apexX, baseY);
        DrawGuide(canvas, ctx, apexX, apexY, 192f, apexY);
        DrawGuide(canvas, ctx, apexX, baseY, 192f, baseY);
        DrawDimension(canvas, ctx, 190f, apexY, 190f, baseY, Symbol(ctx, "height"), 208f, 102f);

        DrawGuide(canvas, ctx, leftX, baseY, leftX, 182f);
        DrawGuide(canvas, ctx, rightX, baseY, rightX, 182f);
        DrawDimension(canvas, ctx, leftX, 182f, rightX, 182f, Symbol(ctx, "base"), 170f, 200f);
    }

    // ----------------------------------------------------------------- trapezoide

    private static void DrawTrapezoid(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float topLeftX = 116f;
        const float topRightX = 224f;
        const float topY = 52f;
        const float bottomLeftX = 54f;
        const float bottomRightX = 286f;
        const float bottomY = 164f;

        var path = new PathF();
        path.MoveTo(topLeftX, topY);
        path.LineTo(topRightX, topY);
        path.LineTo(bottomRightX, bottomY);
        path.LineTo(bottomLeftX, bottomY);
        path.Close();

        FillPath(canvas, ctx, path);
        StrokePath(canvas, ctx, path);

        // Base menor (arriba).
        DrawGuide(canvas, ctx, topLeftX, topY, topLeftX, 34f);
        DrawGuide(canvas, ctx, topRightX, topY, topRightX, 34f);
        DrawDimension(canvas, ctx, topLeftX, 34f, topRightX, 34f, Symbol(ctx, "minorBase"), 170f, 18f);

        // Base mayor (abajo).
        DrawGuide(canvas, ctx, bottomLeftX, bottomY, bottomLeftX, 184f);
        DrawGuide(canvas, ctx, bottomRightX, bottomY, bottomRightX, 184f);
        DrawDimension(canvas, ctx, bottomLeftX, 184f, bottomRightX, 184f, Symbol(ctx, "majorBase"), 170f, 202f);

        // Altura a la izquierda.
        DrawGuide(canvas, ctx, 30f, topY, topLeftX, topY);
        DrawGuide(canvas, ctx, 30f, bottomY, bottomLeftX, bottomY);
        DrawDimension(canvas, ctx, 30f, topY, 30f, bottomY, Symbol(ctx, "height"), 14f, 108f);
    }

    // ------------------------------------------------------------------- círculo

    private static void DrawCircle(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float centerX = 170f;
        const float centerY = 108f;
        const float radius = 68f;

        FillShape(canvas, ctx, c =>
            c.FillEllipse(centerX - radius, centerY - radius, radius * 2f, radius * 2f));
        StrokeShape(canvas, ctx, c =>
            c.DrawEllipse(centerX - radius, centerY - radius, radius * 2f, radius * 2f));

        DrawCenterDot(canvas, ctx, centerX, centerY);
        DrawDimension(
            canvas,
            ctx,
            centerX,
            centerY,
            centerX + radius,
            centerY,
            Symbol(ctx, "radius"),
            centerX + radius * 0.5f,
            centerY - 20f);
    }

    // -------------------------------------------------------------------- sector

    private static void DrawSector(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float centerX = 112f;
        const float centerY = 156f;
        const float radius = 102f;

        var path = new PathF();
        path.MoveTo(centerX, centerY);

        for (int step = 0; step <= 36; step++)
        {
            float degrees = -90f + (90f * step / 36f);
            float radians = degrees * MathF.PI / 180f;
            float x = centerX + radius * MathF.Cos(radians);
            float y = centerY + radius * MathF.Sin(radians);
            path.LineTo(x, y);
        }

        path.Close();

        FillPath(canvas, ctx, path);
        StrokePath(canvas, ctx, path);

        // Arco que marca el ángulo central.
        const float arcRadius = 34f;
        var arc = new PathF();

        for (int step = 0; step <= 24; step++)
        {
            float degrees = -90f + (90f * step / 24f);
            float radians = degrees * MathF.PI / 180f;
            float x = centerX + arcRadius * MathF.Cos(radians);
            float y = centerY + arcRadius * MathF.Sin(radians);

            if (step == 0)
                arc.MoveTo(x, y);
            else
                arc.LineTo(x, y);
        }

        canvas.SaveState();
        canvas.StrokeColor = ctx.Secondary;
        canvas.StrokeSize = 1.6f;
        canvas.DrawPath(arc);
        canvas.RestoreState();

        DrawLabel(canvas, ctx, Symbol(ctx, "angle"), centerX + 42f, centerY - 46f);

        DrawDimension(
            canvas,
            ctx,
            centerX,
            centerY,
            centerX + radius,
            centerY,
            Symbol(ctx, "radius"),
            centerX + radius * 0.5f,
            centerY - 18f);
    }

    // ------------------------------------------------------------------- elipse

    private static void DrawEllipse(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float centerX = 170f;
        const float centerY = 108f;
        const float radiusX = 120f;
        const float radiusY = 64f;

        FillShape(canvas, ctx, c =>
            c.FillEllipse(centerX - radiusX, centerY - radiusY, radiusX * 2f, radiusY * 2f));
        StrokeShape(canvas, ctx, c =>
            c.DrawEllipse(centerX - radiusX, centerY - radiusY, radiusX * 2f, radiusY * 2f));

        DrawCenterDot(canvas, ctx, centerX, centerY);

        DrawDimension(
            canvas,
            ctx,
            centerX,
            centerY,
            centerX + radiusX,
            centerY,
            Symbol(ctx, "semiMajor"),
            centerX + radiusX * 0.55f,
            centerY - 18f);

        DrawDimension(
            canvas,
            ctx,
            centerX,
            centerY,
            centerX,
            centerY - radiusY,
            Symbol(ctx, "semiMinor"),
            centerX + 20f,
            centerY - radiusY * 0.5f);
    }

    // ------------------------------------------------------------- paralelogramo

    private static void DrawParallelogram(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float topLeftX = 110f;
        const float topRightX = 298f;
        const float topY = 52f;
        const float bottomLeftX = 44f;
        const float bottomRightX = 232f;
        const float bottomY = 164f;

        var path = new PathF();
        path.MoveTo(topLeftX, topY);
        path.LineTo(topRightX, topY);
        path.LineTo(bottomRightX, bottomY);
        path.LineTo(bottomLeftX, bottomY);
        path.Close();

        FillPath(canvas, ctx, path);
        StrokePath(canvas, ctx, path);

        // Altura: guía vertical discontinua y cota a la izquierda.
        DrawGuide(canvas, ctx, topLeftX, topY, topLeftX, bottomY);
        DrawGuide(canvas, ctx, 30f, topY, topLeftX, topY);
        DrawGuide(canvas, ctx, 30f, bottomY, bottomLeftX, bottomY);
        DrawDimension(canvas, ctx, 30f, topY, 30f, bottomY, Symbol(ctx, "height"), 14f, 108f);

        // Base.
        DrawGuide(canvas, ctx, bottomLeftX, bottomY, bottomLeftX, 184f);
        DrawGuide(canvas, ctx, bottomRightX, bottomY, bottomRightX, 184f);
        DrawDimension(canvas, ctx, bottomLeftX, 184f, bottomRightX, 184f, Symbol(ctx, "base"), 138f, 202f);
    }

    // ---------------------------------------------------------------------- cubo

    private static void DrawCube(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float frontLeft = 86f;
        const float frontTop = 66f;
        const float frontSize = 100f;
        const float frontRight = frontLeft + frontSize;
        const float frontBottom = frontTop + frontSize;
        const float depthX = 52f;
        const float depthY = -36f;

        float backTopLeftX = frontLeft + depthX;
        float backTopRightX = frontRight + depthX;
        float backTopY = frontTop + depthY;
        float backBottomRightY = frontBottom + depthY;

        // Cara superior.
        var topFace = new PathF();
        topFace.MoveTo(frontLeft, frontTop);
        topFace.LineTo(frontRight, frontTop);
        topFace.LineTo(backTopRightX, backTopY);
        topFace.LineTo(backTopLeftX, backTopY);
        topFace.Close();

        // Cara derecha (profundidad).
        var rightFace = new PathF();
        rightFace.MoveTo(frontRight, frontTop);
        rightFace.LineTo(frontRight, frontBottom);
        rightFace.LineTo(backTopRightX, backBottomRightY);
        rightFace.LineTo(backTopRightX, backTopY);
        rightFace.Close();

        FillPath(canvas, ctx, topFace);
        FillPath(canvas, ctx, rightFace);
        FillShape(canvas, ctx, c =>
            c.FillRectangle(frontLeft, frontTop, frontSize, frontSize));

        StrokePath(canvas, ctx, topFace);
        StrokePath(canvas, ctx, rightFace);
        StrokeShape(canvas, ctx, c =>
            c.DrawRectangle(frontLeft, frontTop, frontSize, frontSize));

        // Largo: borde horizontal inferior de la cara frontal.
        DrawGuide(canvas, ctx, frontLeft, frontBottom, frontLeft, 182f);
        DrawGuide(canvas, ctx, frontRight, frontBottom, frontRight, 182f);
        DrawDimension(canvas, ctx, frontLeft, 182f, frontRight, 182f, Symbol(ctx, "length"), 136f, 199f);

        // Ancho: borde vertical de la cara frontal.
        DrawGuide(canvas, ctx, frontLeft, frontTop, 62f, frontTop);
        DrawGuide(canvas, ctx, frontLeft, frontBottom, 62f, frontBottom);
        DrawDimension(canvas, ctx, 62f, frontTop, 62f, frontBottom, Symbol(ctx, "width"), 42f, 116f);

        // Profundidad: arista superior que se aleja hacia atrás.
        DrawDimension(canvas, ctx, frontRight, frontTop, backTopRightX, backTopY, Symbol(ctx, "depth"), 254f, 48f);
    }

    // ---------------------------------------------------------------------- cono

    private static void DrawCone(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float apexX = 170f;
        const float apexY = 40f;
        const float baseCenterY = 170f;
        const float radiusX = 86f;
        const float radiusY = 26f;

        var body = new PathF();
        body.MoveTo(apexX, apexY);
        body.LineTo(apexX - radiusX, baseCenterY);
        body.LineTo(apexX + radiusX, baseCenterY);
        body.Close();

        FillPath(canvas, ctx, body);
        FillShape(canvas, ctx, c =>
            c.FillEllipse(apexX - radiusX, baseCenterY - radiusY, radiusX * 2f, radiusY * 2f));

        StrokeShape(canvas, ctx, c =>
        {
            c.DrawLine(apexX, apexY, apexX - radiusX, baseCenterY);
            c.DrawLine(apexX, apexY, apexX + radiusX, baseCenterY);
            c.DrawEllipse(apexX - radiusX, baseCenterY - radiusY, radiusX * 2f, radiusY * 2f);
        });

        // Altura: del vértice al centro de la base.
        DrawDimension(
            canvas,
            ctx,
            apexX,
            apexY,
            apexX,
            baseCenterY,
            Symbol(ctx, "height"),
            apexX + 18f,
            104f);

        // Radio de la base.
        DrawDimension(
            canvas,
            ctx,
            apexX,
            baseCenterY,
            apexX + radiusX,
            baseCenterY,
            Symbol(ctx, "radius"),
            apexX + radiusX * 0.52f,
            baseCenterY - 18f);
    }

    // -------------------------------------------------------------------- esfera

    private static void DrawSphere(ICanvas canvas, RectF bounds, AreaDiagramContext ctx)
    {
        const float centerX = 170f;
        const float centerY = 108f;
        const float radius = 76f;

        FillShape(canvas, ctx, c =>
            c.FillEllipse(centerX - radius, centerY - radius, radius * 2f, radius * 2f));
        StrokeShape(canvas, ctx, c =>
            c.DrawEllipse(centerX - radius, centerY - radius, radius * 2f, radius * 2f));

        // Ecuador para dar sensación de volumen.
        canvas.SaveState();
        canvas.StrokeColor = ctx.Secondary;
        canvas.StrokeSize = 1.5f;
        canvas.DrawEllipse(centerX - radius, centerY - radius * 0.3f, radius * 2f, radius * 0.6f);
        canvas.RestoreState();

        DrawCenterDot(canvas, ctx, centerX, centerY);

        DrawDimension(
            canvas,
            ctx,
            centerX,
            centerY,
            centerX + radius,
            centerY,
            Symbol(ctx, "radius"),
            centerX + radius * 0.5f,
            centerY - 20f);
    }

    // ------------------------------------------------------------- herramientas

    private static string Symbol(AreaDiagramContext context, string parameterId) =>
        context.Symbols.TryGetValue(parameterId, out string? symbol) ? symbol : parameterId;

    private static void FillShape(ICanvas canvas, AreaDiagramContext ctx, Action<ICanvas> draw)
    {
        canvas.SaveState();
        canvas.FillColor = ctx.Fill;
        draw(canvas);
        canvas.RestoreState();
    }

    private static void StrokeShape(ICanvas canvas, AreaDiagramContext ctx, Action<ICanvas> draw)
    {
        canvas.SaveState();
        canvas.StrokeColor = ctx.Primary;
        canvas.StrokeSize = 2.4f;
        draw(canvas);
        canvas.RestoreState();
    }

    private static void FillPath(ICanvas canvas, AreaDiagramContext ctx, PathF path)
    {
        canvas.SaveState();
        canvas.FillColor = ctx.Fill;
        canvas.FillPath(path);
        canvas.RestoreState();
    }

    private static void StrokePath(ICanvas canvas, AreaDiagramContext ctx, PathF path)
    {
        canvas.SaveState();
        canvas.StrokeColor = ctx.Primary;
        canvas.StrokeSize = 2.4f;
        canvas.DrawPath(path);
        canvas.RestoreState();
    }

    private static void DrawCenterDot(ICanvas canvas, AreaDiagramContext ctx, float x, float y)
    {
        canvas.SaveState();
        canvas.FillColor = ctx.Primary;
        canvas.FillCircle(x, y, 3.5f);
        canvas.RestoreState();
    }

    private static void DrawGuide(
        ICanvas canvas,
        AreaDiagramContext ctx,
        float x1,
        float y1,
        float x2,
        float y2)
    {
        canvas.SaveState();
        canvas.StrokeColor = ctx.Secondary;
        canvas.StrokeSize = 1f;
        canvas.StrokeDashPattern = new[] { 4f, 4f };
        canvas.DrawLine(x1, y1, x2, y2);
        canvas.RestoreState();
    }

    private static void DrawDimension(
        ICanvas canvas,
        AreaDiagramContext ctx,
        float x1,
        float y1,
        float x2,
        float y2,
        string label,
        float labelX,
        float labelY)
    {
        canvas.SaveState();
        canvas.StrokeColor = ctx.Secondary;
        canvas.StrokeSize = 1.6f;
        canvas.DrawLine(x1, y1, x2, y2);
        DrawArrowHead(canvas, x1, y1, x2, y2);
        DrawArrowHead(canvas, x2, y2, x1, y1);
        canvas.RestoreState();

        DrawLabel(canvas, ctx, label, labelX, labelY);
    }

    private static void DrawArrowHead(ICanvas canvas, float fromX, float fromY, float toX, float toY)
    {
        const float length = 7f;
        const float spread = 0.45f;

        float angle = MathF.Atan2(toY - fromY, toX - fromX);
        float leftX = toX - length * MathF.Cos(angle - spread);
        float leftY = toY - length * MathF.Sin(angle - spread);
        float rightX = toX - length * MathF.Cos(angle + spread);
        float rightY = toY - length * MathF.Sin(angle + spread);

        canvas.DrawLine(toX, toY, leftX, leftY);
        canvas.DrawLine(toX, toY, rightX, rightY);
    }

    private static void DrawLabel(
        ICanvas canvas,
        AreaDiagramContext ctx,
        string text,
        float x,
        float y)
    {
        canvas.SaveState();
        canvas.FontColor = ctx.Primary;
        canvas.FontSize = 16f;
        canvas.DrawString(
            text,
            x - 40f,
            y - 12f,
            80f,
            24f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);
        canvas.RestoreState();
    }
}
