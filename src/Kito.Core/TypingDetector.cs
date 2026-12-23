namespace Kito.Core;

/// <summary>Recognizes continuous typing from the rhythm of key events.</summary>
internal sealed class TypingDetector
{
    private const int NeededTicks = 3 * Behaviour.TicksPerSecond;
    private const int LongestPauseTicks = 1 * Behaviour.TicksPerSecond;

    private int _typingTicks;
    private int _pauseTicks;

    public bool IsTyping => _typingTicks >= NeededTicks;

    public void Advance(int keyEvents)
    {
        _pauseTicks = keyEvents > 0 ? 0 : _pauseTicks + 1;
        if (_pauseTicks > LongestPauseTicks)
        {
            _typingTicks = 0;
        }
        else if (keyEvents > 0 || _typingTicks > 0)
        {
            _typingTicks++;
        }
    }
}
