using System.Numerics;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Core.Geometry;

public sealed record PerspectiveProjection(IReadOnlyList<Vector3> Vertices, double CameraDistance, double FieldOfView)
{
    public const double DegreesToRadians = Math.PI / 180;

    public static PerspectiveProjection Calculate(SizeD surface, PerspectiveSettings perspective)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(surface.Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(surface.Height);
        var halfWidth = (float)(surface.Width / 2);
        var halfHeight = (float)(surface.Height / 2);
        var rotation = Matrix4x4.CreateRotationX((float)(perspective.Pitch * DegreesToRadians)) *
            Matrix4x4.CreateRotationY((float)(perspective.Yaw * DegreesToRadians)) *
            Matrix4x4.CreateRotationZ((float)(perspective.Roll * DegreesToRadians));
        Vector3[] vertices =
        [
            Vector3.Transform(new(-halfWidth, halfHeight, 0), rotation),
            Vector3.Transform(new(halfWidth, halfHeight, 0), rotation),
            Vector3.Transform(new(halfWidth, -halfHeight, 0), rotation),
            Vector3.Transform(new(-halfWidth, -halfHeight, 0), rotation)
        ];

        var diagonal = Math.Sqrt(surface.Width * surface.Width + surface.Height * surface.Height);
        var distance = diagonal * (3.2 - 2.05 * perspective.Strength);
        // Fit the rotated plane around its stationary center, including any existing effect margins.
        var largestX = vertices.Max(point => Math.Abs(point.X * distance / (distance - point.Z)));
        var largestY = vertices.Max(point => Math.Abs(point.Y * distance / (distance - point.Z)));
        var scale = Math.Min(1, Math.Min(halfWidth / largestX, halfHeight / largestY));
        var fieldOfView = 2 * Math.Atan(halfWidth / (distance * scale)) / DegreesToRadians;
        return new PerspectiveProjection(vertices, distance, fieldOfView);
    }
}
