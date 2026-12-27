using Academic.Application.Auth;

namespace Academic.Infrastructure.Security;

/// <summary>
/// Allows five failed attempts per origin within any minute. The count lives in this instance only.
/// </summary>
public sealed class LoginAttemptLimiter(TimeProvider clock, TimeSpan? maxWait = null) : ILoginAttemptLimiter
{
    private const int MaxFailures = 5;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly TimeSpan _maxWait = maxWait ?? TimeSpan.FromSeconds(10);
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Record> _origins = [];
    private DateTimeOffset _nextSweep;

    public async Task<ILoginAttempt?> BeginAsync(string origin, CancellationToken cancellationToken)
    {
        var started = clock.GetTimestamp();
        while (true)
        {
            Task attemptEnded;
            lock (_gate)
            {
                var now = clock.GetUtcNow();
                Sweep(now);

                if (!_origins.TryGetValue(origin, out var record))
                {
                    _origins[origin] = record = new Record();
                }

                record.Forget(now);
                if (record.Failures.Count >= MaxFailures)
                {
                    return null;
                }

                // An attempt in progress may still fail, so it holds its place until it ends.
                if (record.Failures.Count + record.InProgress < MaxFailures)
                {
                    record.InProgress++;
                    return new Attempt(this, origin, now);
                }

                attemptEnded = record.AttemptEnded.Task;
            }

            var remaining = _maxWait - clock.GetElapsedTime(started);
            if (remaining <= TimeSpan.Zero)
            {
                return null;
            }

            try
            {
                await attemptEnded.WaitAsync(remaining, cancellationToken);
            }
            catch (TimeoutException)
            {
                return null;
            }
        }
    }

    // Forgets the origins that have gone quiet, so the memory in use does not grow forever.
    private void Sweep(DateTimeOffset now)
    {
        if (now < _nextSweep)
        {
            return;
        }

        _nextSweep = now + Window;
        foreach (var (origin, record) in _origins)
        {
            record.Forget(now);
            if (record.Failures.Count == 0 && record.InProgress == 0)
            {
                _origins.Remove(origin);
            }
        }
    }

    private void End(string origin, DateTimeOffset begun, bool failed)
    {
        lock (_gate)
        {
            // Never swept away while an attempt is in progress.
            var record = _origins[origin];
            record.InProgress--;
            if (failed)
            {
                record.Failures.Add(begun);
            }

            record.AttemptEnded.SetResult();
            record.AttemptEnded = Record.NewSignal();
        }
    }

    private sealed class Record
    {
        public List<DateTimeOffset> Failures { get; } = [];

        public int InProgress { get; set; }

        // Completed, and replaced, every time an attempt ends.
        public TaskCompletionSource AttemptEnded { get; set; } = NewSignal();

        public static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Forget(DateTimeOffset now) => Failures.RemoveAll(time => now - time >= Window);
    }

    private sealed class Attempt(LoginAttemptLimiter limiter, string origin, DateTimeOffset begun) : ILoginAttempt
    {
        private bool _failed;

        public void Fail() => _failed = true;

        public void Dispose() => limiter.End(origin, begun, _failed);
    }
}
