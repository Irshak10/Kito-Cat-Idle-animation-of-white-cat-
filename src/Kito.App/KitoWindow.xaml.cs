using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Kito.Core;

namespace Kito.App;

/// <summary>
/// The small transparent window that holds Kito. It tells her behaviour what is going on around her,
/// then shows and moves her accordingly. The window moves, not Kito inside it.
/// </summary>
public partial class KitoWindow : Window
{
    private const double StartMargin = 80;
    private const double FallPixelsPerSecondSquared = 3000;
    private const double DragStartDistance = 4;
    private const int FramesPerSecond = 30;
    private const double MediumSize = 80;

    private static readonly TimeSpan TickTime = TimeSpan.FromSeconds(1.0 / Behaviour.TicksPerSecond);
    private static readonly TimeSpan FullScreenCheckTime = TimeSpan.FromSeconds(2);

    private readonly Scenario? _scenario;
    private readonly DispatcherTimer _timer = new() { Interval = TickTime };
    private readonly DispatcherTimer _fullScreenTimer = new() { Interval = FullScreenCheckTime };
    private readonly BubbleWindow _bubble = new();
    private KitoSettings _settings;
    private ScreenArea _area;
    private double _targetLeft;
    private Point? _grabPoint;
    private bool _isDragging;
    private bool _isFalling;
    private bool _wasPetted;
    private int _keyEvents;
    private bool _isHiddenByUser;
    private bool _isFullScreenAppActive;

    internal KitoWindow(SavedData data, Scenario? scenario)
    {
        InitializeComponent();

        _scenario = scenario;
        _settings = data.Settings;
        Behaviour = new Behaviour(Random.Shared, new Needs(data.Fullness, data.Happiness), scenario switch
        {
            Scenario.Idle => KitoState.Idle,
            Scenario.Roll => KitoState.Roll,
            Scenario.Walk => KitoState.Walk,
            Scenario.Sleep => KitoState.Sleep,
            Scenario.Play => KitoState.Play,
            _ => null,
        })
        {
            Settings = data.Settings,
        };

        Topmost = _settings.AlwaysOnTop;
        Width = Height = MediumSize;

        var primary = SystemParameters.WorkArea;
        Left = data.Position?.X - (Width / 2) ?? primary.Right - Width - StartMargin;
        Top = data.Position?.Y - (Height / 2) ?? primary.Bottom - Height;

        _timer.Tick += (_, _) => OnTick();
        IsVisibleChanged += (_, _) => OnVisibilityChanged();
        _fullScreenTimer.Tick += (_, _) => CheckFullScreen();
        _fullScreenTimer.IsEnabled = scenario is null;
    }

    public Behaviour Behaviour { get; }

    public KitoSettings Settings
    {
        get => _settings;
        set
        {
            _settings = value;
            Behaviour.Settings = value;
            Topmost = value.AlwaysOnTop;
            if (_grabPoint is null && !_isFalling)
            {
                StandOnGround();
            }

            UpdateVisibility();
        }
    }

    public bool IsHiddenByUser
    {
        get => _isHiddenByUser;
        set
        {
            _isHiddenByUser = value;
            UpdateVisibility();
        }
    }

    public nint Handle { get; private set; }

    public SavedData GetSavedData() => new()
    {
        Settings = _settings,
        Fullness = Behaviour.Needs.Fullness,
        Happiness = Behaviour.Needs.Happiness,
        Position = new Position(_targetLeft + (Width / 2), _area.Bottom - (Height / 2)),
    };

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        Handle = new WindowInteropHelper(this).Handle;
        NativeMethods.MakeToolWindowWithoutFocus(Handle);
        NativeMethods.ListenForKeyEvents(Handle);
        HwndSource.FromHwnd(Handle).AddHook(OnWindowMessage);
        _bubble.Owner = this;
        _bubble.MouseLeftButtonUp += (_, _) => _wasPetted = true;
        StandOnGround();
    }

    protected override async void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        if (_scenario == Scenario.Hidden)
        {
            // Stay visible long enough for the performance tests to measure the start time.
            await Task.Delay(TimeSpan.FromSeconds(1));
            Hide();
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (CaptureMouse())
        {
            StopMoving();
            _isFalling = false;
            _grabPoint = e.GetPosition(this);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_grabPoint is not { } grab)
        {
            return;
        }

        var offset = e.GetPosition(this) - grab;
        _isDragging |= offset.Length >= DragStartDistance;
        if (_isDragging)
        {
            Left += offset.X;
            Top += offset.Y;
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        _wasPetted |= _grabPoint is not null && !_isDragging;
        ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        if (_grabPoint is not null)
        {
            _grabPoint = null;
            _isDragging = false;
            FallToGround();
        }
    }

    private void OnTick()
    {
        var step = Behaviour.Advance(LookAround());
        _wasPetted = false;
        _keyEvents = 0;

        Kito.Show(step.Pose);
        if (step.MoveX != 0 && _grabPoint is null)
        {
            MoveSideways(step.MoveX * Width / MediumSize);
        }

        _bubble.Say(step.Bubble, this, _area);
    }

    private void OnVisibilityChanged()
    {
        _timer.IsEnabled = IsVisible;
        if (!IsVisible)
        {
            _bubble.Hide();
        }
    }

    private void CheckFullScreen()
    {
        _isFullScreenAppActive = _settings.HideDuringFullScreen && NativeMethods.IsFullScreenAppActive();
        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        var shouldShow = !_isHiddenByUser && !(_isFullScreenAppActive && _settings.HideDuringFullScreen);
        if (shouldShow && !IsVisible)
        {
            Show();
        }
        else if (!shouldShow && IsVisible)
        {
            Hide();
        }
    }

    private Surroundings LookAround()
    {
        var isAwake = Behaviour.State != KitoState.Sleep;
        return new Surroundings
        {
            Now = DateTimeOffset.Now,
            SinceInput = NativeMethods.GetTimeSinceInput(),
            Kito = new Position(Left + (Width / 2), Top + (Height / 2)),
            Cursor = isAwake ? GetCursor() : null,
            KeyEvents = _keyEvents,
            IsHeld = _isDragging,
            IsFalling = _isFalling,
            WasPetted = _wasPetted,
            AtLeftEdge = _targetLeft <= _area.Left,
            AtRightEdge = _targetLeft >= _area.Right - Width,
        };
    }

    private Position? GetCursor()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        return NativeMethods.GetCursorPosition() is { } cursor
            ? new Position(cursor.X / dpi.DpiScaleX, cursor.Y / dpi.DpiScaleY)
            : null;
    }

    /// <summary>Glides to the next position during one tick, so movement is smoother than the picture frames.</summary>
    private void MoveSideways(double distance)
    {
        (_targetLeft, _) = Ground.Place(_targetLeft + distance, Width, Height, _area);
        var glide = new DoubleAnimation(_targetLeft, TickTime);
        Timeline.SetDesiredFrameRate(glide, FramesPerSecond);
        BeginAnimation(LeftProperty, glide);
    }

    private void FallToGround()
    {
        var (left, ground) = FindGround();
        Left = left;
        _targetLeft = left;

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
            // A fall that was interrupted by a new grab also completes; only the real landing counts.
            if (_isFalling)
            {
                StandOnGround();
            }
        };
        _isFalling = true;
        BeginAnimation(TopProperty, fall);
    }

    /// <summary>Stops walking or falling and stays exactly where she is now.</summary>
    private void StopMoving()
    {
        var (left, top) = (Left, Top);
        BeginAnimation(LeftProperty, null);
        BeginAnimation(TopProperty, null);
        (Left, Top) = (left, top);
        _targetLeft = left;
    }

    private void StandOnGround()
    {
        StopMoving();
        _isFalling = false;
        FitSize();
        (Left, Top) = FindGround();
        _targetLeft = Left;
    }

    /// <summary>Applies the chosen size for the current display scaling, keeping her middle in place.</summary>
    private void FitSize()
    {
        var size = SpriteScale.GetWindowSize(_settings.Size, VisualTreeHelper.GetDpi(this).DpiScaleX);
        Left += (Width - size) / 2;
        Width = size;
        Height = size;
    }

    private (double Left, double Top) FindGround()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var area = NativeMethods.GetWorkArea(Handle);
        _area = new ScreenArea(
            area.Left / dpi.DpiScaleX,
            area.Top / dpi.DpiScaleY,
            area.Right / dpi.DpiScaleX,
            area.Bottom / dpi.DpiScaleY);
        return Ground.Place(Left, Width, Height, _area);
    }

    private nint OnWindowMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.KeyEventMessage)
        {
            // Only counted: the details of the event, such as which key it was, are never requested from Windows.
            _keyEvents++;
        }
        else if (NativeMethods.IsScreenLayoutChange(message, wParam))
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
