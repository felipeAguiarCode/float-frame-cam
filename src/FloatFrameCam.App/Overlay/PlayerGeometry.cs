using System.Windows;
using System.Windows.Media;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

internal static class PlayerGeometry
{
    public static Geometry Create(SizeD body, CornerRadii corners, CameraShape shape, double fullness = 0)
    {
        var rect = new Rect(0, 0, body.Width, body.Height);
        var shapeAmount = 1 - fullness;
        var quarter = .25 * shapeAmount;
        Geometry geometry = shape switch
        {
            CameraShape.Circle or CameraShape.Oval when fullness == 0 => new EllipseGeometry(rect),
            CameraShape.Circle or CameraShape.Oval => new RectangleGeometry(rect,
                body.Width * shapeAmount / 2, body.Height * shapeAmount / 2),
            CameraShape.Hexagon => CreatePolygon(body,
                [new(quarter, 0), new(1 - quarter, 0), new(1, .5), new(1 - quarter, 1), new(quarter, 1), new(0, .5)]),
            CameraShape.Diamond => CreatePolygon(body,
                [new(quarter, quarter), new(.5, 0), new(1 - quarter, quarter), new(1, .5),
                    new(1 - quarter, 1 - quarter), new(.5, 1), new(quarter, 1 - quarter), new(0, .5)]),
            _ when corners == CornerRadii.Uniform(corners.TopLeft) => new RectangleGeometry(rect, corners.TopLeft, corners.TopLeft),
            _ => CreateRoundedPath(body, corners)
        };
        geometry.Freeze();
        return geometry;
    }

    private static StreamGeometry CreatePolygon(SizeD body, Point[] vertices)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        Point Scale(Point vertex) => new(vertex.X * body.Width, vertex.Y * body.Height);
        path.BeginFigure(Scale(vertices[0]), isFilled: true, isClosed: true);
        for (var i = 1; i < vertices.Length; i++)
            path.LineTo(Scale(vertices[i]), isStroked: true, isSmoothJoin: false);
        return geometry;
    }

    private static StreamGeometry CreateRoundedPath(SizeD body, CornerRadii corners)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        var (width, height) = body;
        var (topLeft, topRight, bottomRight, bottomLeft) = corners;

        path.BeginFigure(new Point(topLeft, 0), isFilled: true, isClosed: true);
        path.LineTo(new Point(width - topRight, 0), isStroked: true, isSmoothJoin: false);
        AppendCorner(path, new Point(width, topRight), topRight);
        path.LineTo(new Point(width, height - bottomRight), isStroked: true, isSmoothJoin: false);
        AppendCorner(path, new Point(width - bottomRight, height), bottomRight);
        path.LineTo(new Point(bottomLeft, height), isStroked: true, isSmoothJoin: false);
        AppendCorner(path, new Point(0, height - bottomLeft), bottomLeft);
        path.LineTo(new Point(0, topLeft), isStroked: true, isSmoothJoin: false);
        AppendCorner(path, new Point(topLeft, 0), topLeft);
        return geometry;
    }

    private static void AppendCorner(StreamGeometryContext path, Point end, double radius)
    {
        if (radius > 0)
            path.ArcTo(end, new Size(radius, radius), 0, isLargeArc: false,
                SweepDirection.Clockwise, isStroked: true, isSmoothJoin: true);
    }
}
