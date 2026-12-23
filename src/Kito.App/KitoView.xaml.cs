using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Kito.Core;

namespace Kito.App;

/// <summary>Draws Kito's current pose. The timer runs only while she is visible.</summary>
public partial class KitoView : UserControl
{
    private readonly BitmapSource[] _tail = Sprite.Load("Tail");
    private readonly BitmapSource[] _body = Sprite.Load("Body");
    private readonly BitmapSource[] _head = Sprite.Load("Head");
    private readonly BitmapSource[] _roll = Sprite.Load("Roll");
    private readonly IdleAnimator _animator = new(Random.Shared);
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1.0 / IdleAnimator.TicksPerSecond) };

    public KitoView()
    {
        InitializeComponent();
        Show(_animator.Advance());

        _timer.Tick += (_, _) => OnTick();
        IsVisibleChanged += (_, _) => _timer.IsEnabled = IsVisible;
    }

    /// <summary>Used by the performance tests to measure continuous movement.</summary>
    public bool RollsNonstop { get; set; }

    public void StopRolling()
    {
        if (_animator.IsRolling)
        {
            _animator.StopRolling();
            Show(_animator.Advance());
        }
    }

    private void OnTick()
    {
        if (RollsNonstop && !_animator.IsRolling)
        {
            _animator.StartRolling();
        }

        Show(_animator.Advance());
    }

    private void Show(Pose pose)
    {
        var sitting = pose.Roll is null ? Visibility.Visible : Visibility.Hidden;
        Tail.Visibility = sitting;
        Body.Visibility = sitting;
        Head.Visibility = sitting;
        Roll.Visibility = pose.Roll is null ? Visibility.Hidden : Visibility.Visible;

        if (pose.Roll is { } roll)
        {
            Roll.Source = _roll[roll];
            return;
        }

        Tail.Source = _tail[pose.Tail];
        Body.Source = _body[pose.Body];
        Head.Source = _head[(int)pose.Head];
        HeadOffset.Y = pose.HeadDrop * ActualHeight / _head[0].PixelHeight;
    }
}
