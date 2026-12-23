using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Kito.Core;

namespace Kito.App;

/// <summary>The small transparent window that holds Kito. The window moves, not Kito inside it.</summary>
public partial class KitoWindow : Window
{
    private const double StartMargin = 80;
    private const double FallPixelsPerSecondSquared = 3000;
    private const int FramesPerSecond = 30;

    private Point? _grabPoint;

    public KitoWindow()
    {
        InitializeComponent();

        var primary = SystemParameters.WorkArea;
        Left = primary.Right - Width - StartMargin;
        Top = primary.Bottom - Height;
    }

    public nint Handle { get; private set; }

    /// <summary>Keeps Kito in one situation, for the performance tests.</summary>
    internal async Task HoldAsync(Scenario scenario)
    {
        switch (scenario)
        {
            case Scenario.Hidden:
                // Stay visible long enough for the tests to measure the start time.
                await Task.Delay(TimeSpan.FromSeconds(1));
                Hide();
                break;
            case Scenario.Roll:
                Kito.RollsNonstop = true;
                break;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        Handle = new WindowInteropHelper(this).Handle;
        NativeMethods.MakeToolWindowWithoutFocus(Handle);
        HwndSource.FromHwnd(Handle).AddHook(OnWindowMessage);
        StandOnGround();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (CaptureMouse())
        {
            StopFalling();
            Kito.StopRolling();
            _grabPoint = e.GetPosition(this);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_grabPoint is { } grab)
        {
            var offset = e.GetPosition(this) - grab;
            Left += offset.X;
            Top += offset.Y;
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        if (_grabPoint is not null)
        {
            _grabPoint = null;
            FallToGround();
        }
    }

    private void FallToGround()
    {
        var (left, ground) = FindGround();
        Left = left;

        var height = ground - Top;
        if (height <= 0)
        {
            Top = ground;
            return;
        }

        var fall = new DoubleAnimation(Top, ground, TimeSpan.FromSeconds(Math.Sqrt(2 * height / FallPixelsPerSecondSquared)))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
            FillBehavior = FillBehavior.Stop,
        };
        Timeline.SetDesiredFrameRate(fall, FramesPerSecond);
        fall.Completed += (_, _) =>
        {
            // A fall that was interrupted by a new drag also completes; only the real landing counts.
            if (_grabPoint is null)
            {
                StandOnGround();
            }
        };
        BeginAnimation(TopProperty, fall);
    }

    private void StopFalling()
    {
        var top = Top;
        BeginAnimation(TopProperty, null);
        Top = top;
    }

    private void StandOnGround()
    {
        BeginAnimation(TopProperty, null);
        (Left, Top) = FindGround();
    }

    private (double Left, double Top) FindGround()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var area = NativeMethods.GetWorkArea(Handle);
        var scaled = new ScreenArea(
            area.Left / dpi.DpiScaleX,
            area.Top / dpi.DpiScaleY,
            area.Right / dpi.DpiScaleX,
            area.Bottom / dpi.DpiScaleY);
        return Ground.Place(Left, Width, Height, scaled);
    }

    private nint OnWindowMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (NativeMethods.IsScreenLayoutChange(message, wParam))
        {
            // Wait until WPF has processed the change, so size and scaling are up to date.
            Dispatcher.BeginInvoke(() =>
            {
                if (_grabPoint is null)
                {
                    StandOnGround();
                }
            });
        }

        return 0;
    }
}
