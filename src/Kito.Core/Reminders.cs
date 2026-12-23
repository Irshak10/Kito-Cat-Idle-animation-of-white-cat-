namespace Kito.Core;

/// <summary>
/// Decides when a break or water reminder is due. Reminders wait while the user is away,
/// and being away counts as a break.
/// </summary>
internal sealed class Reminders
{
    private static readonly TimeSpan AwayTime = TimeSpan.FromMinutes(5);

    private readonly Countdown _break = new();
    private readonly Countdown _water = new();

    /// <summary>The reminder that is due now, until it is dismissed.</summary>
    public Bubble? Due { get; private set; }

    /// <param name="absence">How long the user had been away when their latest input arrived.</param>
    public void Advance(DateTimeOffset now, TimeSpan sinceInput, TimeSpan absence, KitoSettings settings)
    {
        _break.Follow(settings.BreakReminder, now);
        _water.Follow(settings.WaterReminder, now);

        if ((Due == Bubble.Break && !settings.BreakReminder.IsOn) || (Due == Bubble.Water && !settings.WaterReminder.IsOn))
        {
            Due = null;
        }

        var isAway = sinceInput >= AwayTime;
        if (isAway || absence >= AwayTime)
        {
            _break.Restart(now);
            Due = Due == Bubble.Break ? null : Due;
        }

        if (isAway || Due is not null)
        {
            return;
        }

        if (_break.IsDue(now))
        {
            Due = Bubble.Break;
            _break.Restart(now);
        }
        else if (_water.IsDue(now))
        {
            Due = Bubble.Water;
            _water.Restart(now);
        }
    }

    public void Dismiss() => Due = null;

    private sealed class Countdown
    {
        private ReminderSettings? _settings;
        private DateTimeOffset _start;

        /// <summary>Starts again whenever the user changes the reminder.</summary>
        public void Follow(ReminderSettings settings, DateTimeOffset now)
        {
            if (settings != _settings)
            {
                _settings = settings;
                _start = now;
            }
        }

        public void Restart(DateTimeOffset now) => _start = now;

        public bool IsDue(DateTimeOffset now) => _settings is { IsOn: true } settings && now - _start >= TimeSpan.FromMinutes(settings.Minutes);
    }
}
