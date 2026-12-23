namespace Kito.Core;

/// <summary>What Kito is doing. When several apply at once, the later one in this list wins.</summary>
public enum KitoState
{
    Idle,
    Groom,
    Roll,
    Walk,
    Curious,
    Chase,
    Typing,
    Sleep,
    WelcomeBack,
    Petted,
    Dragged,
}
