namespace WindowsGrid.E2E;

/// <summary>An ordinary window to drag around. It counts input that it should never see.</summary>
internal sealed class TargetWindow : Form
{
    private int _strayInputs;

    private TargetWindow(Rectangle bounds, string title)
    {
        Text = title;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        KeyPreview = true;
        MouseDown += (_, _) => _strayInputs++;
        KeyDown += (_, _) => _strayInputs++;
    }

    public nint WindowHandle { get; private set; }

    public int StrayInputs => Volatile.Read(ref _strayInputs);

    public static TargetWindow Open(Rectangle bounds, string title = "WindowsGrid E2E target")
    {
        TargetWindow window = null!;
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            window = new TargetWindow(bounds, title);
            window.Shown += (_, _) =>
            {
                window.WindowHandle = window.Handle;
                ready.Set();
            };
            Application.Run(window);
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        return window;
    }

    public void Reset(Rectangle bounds) => Invoke(() =>
    {
        WindowState = FormWindowState.Normal;
        Bounds = bounds;
        TopMost = true;
        TopMost = false;
        Activate();
        _strayInputs = 0;
    });

    public void Shut() => Invoke(Close);
}
