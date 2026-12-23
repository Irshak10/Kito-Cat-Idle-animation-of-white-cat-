using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Kito.Core;

namespace Kito.App;

/// <summary>Draws Kito's current pose.</summary>
public partial class KitoView : UserControl
{
    private readonly BitmapSource[] _tail = Sprite.Load("Tail");
    private readonly BitmapSource[] _body = Sprite.Load("Body");
    private readonly BitmapSource[] _head = Sprite.Load("Head");
    private readonly BitmapSource[] _paw = Sprite.Load("Paw");
    private readonly BitmapSource[] _props = Sprite.Load("Props");
    private readonly BitmapSource[] _hearts = Sprite.Load("Hearts");
    private readonly Dictionary<Clip, BitmapSource[]> _clips =
        Enum.GetValues<Clip>().ToDictionary(clip => clip, clip => Sprite.Load(clip.ToString()));

    public KitoView()
    {
        InitializeComponent();
        Show(new Pose());
    }

    public void Show(Pose pose)
    {
        if (pose.Whole is { } whole)
        {
            Whole.Source = _clips[whole.Clip][whole.Frame];
            Direction.ScaleX = whole.FacesLeft ? -1 : 1;
            Whole.Visibility = Visibility.Visible;
            Sitting.Visibility = Visibility.Hidden;
            return;
        }

        Tail.Source = pose.Tail is { } tail ? _tail[tail] : null;
        Body.Source = _body[(int)pose.Body];
        Head.Source = _head[(int)pose.Head];
        Paw.Source = pose.WashingPaw is { } paw ? _paw[paw] : null;
        Prop.Source = pose.Prop is { } prop ? _props[(int)prop] : null;
        Hearts.Source = pose.Hearts is { } hearts ? _hearts[hearts] : null;
        HeadOffset.X = pose.HeadShift * ActualWidth / SpriteScale.GridSize;
        HeadOffset.Y = pose.HeadDrop * ActualHeight / SpriteScale.GridSize;
        Sitting.Visibility = Visibility.Visible;
        Whole.Visibility = Visibility.Hidden;
    }
}
