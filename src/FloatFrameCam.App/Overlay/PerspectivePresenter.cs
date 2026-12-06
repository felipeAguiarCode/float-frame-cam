using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

internal sealed class PerspectivePresenter(Panel root, FrameworkElement surface, FrameworkElement focusTarget)
{
    private Viewport3D? _viewport;
    private Viewport2DVisual3D? _plane;
    private PerspectiveSettings? _lastSettings;
    private SizeD _lastSize;

    public void Update(PerspectiveSettings settings, SizeD size, bool fullscreen)
    {
        var enabled = settings.Enabled && !fullscreen;
        var active = _plane?.Visual is not null;
        if (!enabled && !active)
            return;
        if (enabled && active && _lastSettings == settings && _lastSize == size)
            return;

        var restoreFocus = focusTarget.IsKeyboardFocusWithin;
        if (!enabled)
        {
            _plane!.Visual = null;
            root.Children.Remove(_viewport!);
            root.Children.Add(surface);
        }
        else
        {
            EnsureViewport();
            ApplyProjection(PerspectiveProjection.Calculate(size, settings));
            _lastSettings = settings;
            _lastSize = size;
            if (!active)
            {
                root.Children.Remove(surface);
                _plane!.Visual = surface;
                root.Children.Add(_viewport!);
            }
        }

        if (active != enabled && restoreFocus && Window.GetWindow(root)?.IsActive == true)
            focusTarget.Focus();
    }

    private void EnsureViewport()
    {
        if (_viewport is not null)
            return;

        var material = new DiffuseMaterial(Brushes.White);
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
        _plane = new Viewport2DVisual3D { Material = material };
        _viewport = new Viewport3D { ClipToBounds = false };
        _viewport.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        _viewport.Children.Add(_plane);
    }

    private void ApplyProjection(PerspectiveProjection projection)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection(projection.Vertices.Select(point => new Point3D(point.X, point.Y, point.Z))),
            TextureCoordinates = new PointCollection([new(0, 0), new(1, 0), new(1, 1), new(0, 1)]),
            TriangleIndices = new Int32Collection([0, 3, 2, 0, 2, 1])
        };
        mesh.Freeze();
        _plane!.Geometry = mesh;
        _viewport!.Camera = new PerspectiveCamera(new Point3D(0, 0, projection.CameraDistance),
            new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), projection.FieldOfView);
    }
}
