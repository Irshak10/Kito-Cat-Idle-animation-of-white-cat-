using System.Windows;
using System.Windows.Interop;
using Kito.Core;

namespace Kito.App;

/// <summary>Kito's speech bubble. It floats just above her and points at her.</summary>
public partial class BubbleWindow : Window
{
    private const double Gap = 2;

    public BubbleWindow()
    {
        InitializeComponent();
    }

    /// <summary>Shows what she says above the given window, or hides the bubble when she says nothing.</summary>
    public void Say(Bubble? bubble, Window kito, ScreenArea area)
    {
        if (bubble is null)
        {
            Hide();
            return;
        }

        Message.Text = bubble switch
        {
            Bubble.Hungry => "Meow! I'm hungry!",
            Bubble.Break => "Time for a break! Stretch a little.",
            Bubble.Water => "Time to drink some water!",
            _ => throw new ArgumentOutOfRangeException(nameof(bubble), bubble, null),
        };
        UpdateLayout();
        MoveAbove(kito, area);
        Topmost = kito.Topmost;
        if (!IsVisible)
        {
            Show();
            MoveAbove(kito, area);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        NativeMethods.MakeToolWindowWithoutFocus(new WindowInteropHelper(this).Handle);
    }

    private void MoveAbove(Window kito, ScreenArea area)
    {
        var middle = kito.Left + (kito.Width / 2);
        Left = Math.Clamp(middle - (ActualWidth / 2), area.Left, Math.Max(area.Left, area.Right - ActualWidth));
        Top = kito.Top - ActualHeight - Gap;
        Pointer.Margin = new Thickness(Math.Max(0, middle - Left - (Pointer.ActualWidth / 2)), -2, 0, 0);
    }
}
