namespace WolfTrails.Core.Scoring;

public sealed record ScoringOptions(
    double UnlockAccuracy = 0.90,
    int PauseThresholdSeconds = 3,
    bool TreatShiftCapsLockAsCorrect = false);

public sealed record ScoringSnapshot(
    int Position,
    int Attempts,
    int CorrectAttempts,
    int CompletedCharacters,
    double ActiveSeconds,
    bool Paused,
    bool Finished,
    double Accuracy,
    double Wpm,
    string? Hint);

public sealed class LessonScorer
{
    private readonly string _target;
    private readonly ScoringOptions _options;
    private int _position;
    private int _attempts;
    private int _correct;
    private int _completed;
    private bool _started;
    private readonly Func<double> _clock;
    private double _lastTime;
    private double _activeSeconds;
    private bool _paused;

    public LessonScorer(string target, ScoringOptions? options = null, Func<double>? clock = null)
    {
        if (string.IsNullOrEmpty(target))
            throw new ArgumentException("Target text is required.", nameof(target));
        _target = target;
        _options = options ?? new ScoringOptions();
        _clock = clock ?? (() => (double)System.Diagnostics.Stopwatch.GetTimestamp() / System.Diagnostics.Stopwatch.Frequency);
    }

    public string Target => _target;
    public bool Paused => _paused;

    public bool Pause()
    {
        if (_paused || Finished)
            return false;
        Tick();
        _paused = true;
        return true;
    }

    public bool Resume()
    {
        if (!_paused || Finished)
            return false;
        Tick();
        _paused = false;
        _lastTime = _clock();
        return true;
    }

    public void MarkActivity() => Tick();

    public void IgnoreKey() => Tick();

    public ScoringSnapshot Record(char input)
    {
        if (Finished)
            return Snapshot("Already finished.");
        if (_paused) return Snapshot("Paused.");
        if (!_started) { _started = true; _lastTime = _clock(); }
        Tick();
        _attempts++;
        if (input == _target[_position])
        {
            _correct++;
            _position++;
            _completed++;
            if (_position == _target.Length)
            {
                Tick();
                return Snapshot(null);
            }
            return Snapshot(null);
        }

        string expected = _target[_position] == ' ' ? "the space bar" : $"'{_target[_position]}'";
        string finger = FingerHint(_target[_position]);
        string hint = $"Not quite — look for {expected}{(string.IsNullOrEmpty(finger) ? "" : $" with {finger}")}. Stay relaxed and try again.";
        return Snapshot(hint);
    }

    public ScoringSnapshot Snapshot(string? forcedHint = null)
    {
        Tick();
        double accuracy = _attempts == 0 ? 1.0 : (double)_correct / _attempts;
        double minutes = Math.Max(_activeSeconds, 1.0 / 60.0) / 60.0;
        double wpm = _started ? Math.Round(_completed / 5.0 / minutes, 1) : 0;
        return new ScoringSnapshot(
            _position, _attempts, _correct, _completed, Math.Round(_activeSeconds, 2),
            _paused, Finished, Math.Round(accuracy, 4), wpm, forcedHint);
    }

    public bool CanUnlock => Finished && Snapshot().Accuracy >= _options.UnlockAccuracy;

    public bool Finished => _position == _target.Length;

    private void Tick()
    {
        double now = _clock();
        if (_started && !_paused && !Finished) _activeSeconds += Math.Max(0, now - _lastTime);
        _lastTime = now;
    }

    private static string FingerHint(char c)
    {
        var finger = FingerMap.Get(c);
        return finger switch
        {
            Finger.LeftPinky => "your left pinky",
            Finger.LeftRing => "your left ring finger",
            Finger.LeftMiddle => "your left middle finger",
            Finger.LeftIndex => "your left index finger",
            Finger.RightIndex => "your right index finger",
            Finger.RightMiddle => "your right middle finger",
            Finger.RightRing => "your right ring finger",
            Finger.RightPinky => "your right pinky",
            Finger.LeftThumb => "your left thumb",
            Finger.RightThumb => "your right thumb",
            Finger.Any => "your thumbs",
            _ => string.Empty
        };
    }
}

public static class FingerMap
{
    private static readonly System.Collections.Generic.Dictionary<char, Finger> _lookup = Build();

    public static Finger Get(char c)
    {
        if (c >= 'A' && c <= 'Z')
            c = (char)(c + 32);
        return _lookup.TryGetValue(c, out var f) ? f : Finger.Any;
    }

    private static System.Collections.Generic.Dictionary<char, Finger> Build()
    {
        var d = new System.Collections.Generic.Dictionary<char, Finger>();
        void Add(Finger f, params char[] keys) { foreach (var k in keys) d[k] = f; }
        Add(Finger.LeftPinky, '`','~','1','!','q','a','z');
        Add(Finger.LeftRing, '2','@','w','s','x');
        Add(Finger.LeftMiddle, '3','#','e','d','c');
        Add(Finger.LeftIndex, '4','$','5','%','r','t','f','g','v','b');
        Add(Finger.RightIndex, '6','^','7','&','y','u','h','j','n','m');
        Add(Finger.RightMiddle, '8','*','i','k',',','<');
        Add(Finger.RightRing, '9','(','o','l','.','>');
        Add(Finger.RightPinky, '0',')','-','_','=','+','p','[','{',']','}', '\\','|',';',':','\'','"','/','?');
        d[' '] = Finger.Any;
        return d;
    }
}
