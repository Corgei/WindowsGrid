using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>The grid drawn over one monitor during the gesture. It never takes input or focus.</summary>
internal sealed class OverlayWindow : Window
{
    private readonly GridView _view = new();
    private Settings _settings;

    public OverlayWindow(Settings settings)
    {
        _settings = settings;
        Title = "WindowsGrid overlay";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        IsHitTestVisible = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = _view;
        Native.MakeClickThrough(new WindowInteropHelper(this).EnsureHandle());
        Configure(settings);
    }

    public void Configure(Settings settings)
    {
        _settings = settings;
        _view.Configure(settings);
        Native.SetBlur(new WindowInteropHelper(this).Handle, settings.BlurBackground);
    }

    public void ShowPlacement(GridPlacement placement, nint draggedWindow)
    {
        _view.Show(placement);
        nint handle = new WindowInteropHelper(this).Handle;
        var area = placement.Layout.Area;
        bool wasVisible = IsVisible;
        if (wasVisible && Native.TryGetOuterRect(handle, out var current) && current == area)
            return;

        // Position first, so that the overlay does not flash on the monitor it was on last.
        MoveTo(handle, area);
        if (!wasVisible)
            Show();
        // Crossing to a monitor with another scale makes WPF resize the window once more.
        MoveTo(handle, area);
        Native.SetWindowPos(handle, _settings.CoverWindow ? Native.HWND_TOPMOST : Native.HWND_NOTOPMOST,
            0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        if (!_settings.CoverWindow)
        {
            Native.SetWindowPos(handle, draggedWindow,
                0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }
    }

    private static void MoveTo(nint handle, RectI area) => Native.SetWindowPos(
        handle, 0, area.Left, area.Top, area.Width, area.Height, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);

    private sealed class GridView : FrameworkElement
    {
        private GridPlacement? _placement;
        private Brush _background = Brushes.Transparent, _selection = Brushes.Transparent, _marker = Brushes.Transparent;
        private Pen _line = new(), _border = new();

        public void Configure(Settings settings)
        {
            Opacity = settings.OverlayOpacity;
            _background = BrushOf(settings.BackgroundColor, 0.75);
            _selection = BrushOf(settings.SelectionColor, 1);
            _marker = BrushOf(settings.GridColor, 1);
            _line = PenOf(BrushOf(settings.GridColor, 0.55), 1);
            _border = PenOf(BrushOf(settings.GridColor, 1), 2);
            InvalidateVisual();
        }

        public void Show(GridPlacement placement)
        {
            _placement = placement;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (_placement is not { } placement || ActualWidth <= 0 || ActualHeight <= 0)
                return;
            // Layout is in physical pixels; WPF draws in units of the monitor's scale.
            var area = placement.Layout.Area;
            double scaleX = ActualWidth / area.Width, scaleY = ActualHeight / area.Height;
            Rect ToView(RectI r) => new(
                (r.Left - area.Left) * scaleX, (r.Top - area.Top) * scaleY, r.Width * scaleX, r.Height * scaleY);

            dc.DrawRectangle(_background, null, new Rect(0, 0, ActualWidth, ActualHeight));
            var selection = ToView(placement.Layout.BoundsOf(placement.Span));
            dc.DrawRectangle(_selection, null, selection);

            for (int c = 1; c < placement.Layout.Columns; c++)
            {
                double x = (placement.Layout.CornerOf(new Cell(c, 0)).X - area.Left) * scaleX;
                dc.DrawLine(_line, new Point(x, 0), new Point(x, ActualHeight));
            }
            for (int r = 1; r < placement.Layout.Rows; r++)
            {
                double y = (placement.Layout.CornerOf(new Cell(0, r)).Y - area.Top) * scaleY;
                dc.DrawLine(_line, new Point(0, y), new Point(ActualWidth, y));
            }

            dc.DrawRectangle(null, _border, selection);
            var start = ToView(placement.Layout.BoundsOf(CellSpan.Between(placement.Start, placement.Start)));
            double radius = Math.Min(start.Width, start.Height) * 0.12;
            dc.DrawEllipse(_marker, null, Center(start), radius, radius);
            if (placement.Resizes)
            {
                // The end marker sits in the corner cell opposite the start.
                var span = placement.Span;
                var end = new Cell(
                    placement.Start.Column == span.FirstColumn ? span.LastColumn : span.FirstColumn,
                    placement.Start.Row == span.FirstRow ? span.LastRow : span.FirstRow);
                var endCell = ToView(placement.Layout.BoundsOf(CellSpan.Between(end, end)));
                dc.DrawEllipse(null, _border, Center(endCell), radius, radius);
            }
        }

        private static Point Center(Rect r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);

        private static SolidColorBrush BrushOf(string color, double opacity)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)) { Opacity = opacity };
            brush.Freeze();
            return brush;
        }

        private static Pen PenOf(Brush brush, double thickness)
        {
            var pen = new Pen(brush, thickness);
            pen.Freeze();
            return pen;
        }
    }
}
