using System.Diagnostics;
using Academic.Application.Auth;
using Academic.Infrastructure.Security;
using Shouldly;

namespace Academic.IntegrationTests.Auth;

[Trait("HU", "BE-AUT-01")]
public class SecurityServiceTests
{
    // RNF-02
    [Fact]
    public void Passwords_are_hashed_with_bcrypt_at_work_factor_12()
    {
        var hasher = new BcryptPasswordHasher();

        var hash = hasher.Hash("Demo1234");

        hash.ShouldMatch(@"^\$2[aby]\$12\$");
        hasher.Verify("Demo1234", hash).ShouldBeTrue();
        hasher.Verify("Wrong1234", hash).ShouldBeFalse();
        hasher.Verify("Demo1234", null).ShouldBeFalse();
    }

    // An unknown account must not answer noticeably faster than a wrong password.
    [Fact]
    public void Verifying_without_a_hash_costs_about_as_much_as_a_real_verification()
    {
        var hasher = new BcryptPasswordHasher();
        var hash = hasher.Hash("Demo1234");
        hasher.Verify("Wrong1234", hash);
        hasher.Verify("Wrong1234", null);
        var real = TimeSpan.MaxValue;
        var decoy = TimeSpan.MaxValue;

        // The fastest of several runs leaves out the pauses of a busy machine.
        for (var run = 0; run < 3; run++)
        {
            real = Fastest(real, () => hasher.Verify("Wrong1234", hash));
            decoy = Fastest(decoy, () => hasher.Verify("Wrong1234", null));
        }

        decoy.ShouldBeGreaterThan(real / 4);
    }

    private static TimeSpan Fastest(TimeSpan best, Func<bool> verify)
    {
        var started = Stopwatch.GetTimestamp();
        verify();
        var elapsed = Stopwatch.GetElapsedTime(started);
        return elapsed < best ? elapsed : best;
    }

    [Fact]
    public async Task A_failed_attempt_stops_counting_a_minute_later_and_rejections_do_not_extend_the_wait()
    {
        var clock = new ManualClock();
        var limiter = new LoginAttemptLimiter(clock);
        await FailTimesAsync(limiter, 1);
        clock.Advance(TimeSpan.FromSeconds(30));
        await FailTimesAsync(limiter, 4);
        (await BeginAsync(limiter)).ShouldBeNull();

        clock.Advance(TimeSpan.FromSeconds(31));

        await FailTimesAsync(limiter, 1);
        (await BeginAsync(limiter)).ShouldBeNull();
    }

    [Fact]
    public async Task An_attempt_that_did_not_fail_is_given_back()
    {
        var limiter = new LoginAttemptLimiter(new ManualClock());

        for (var attempt = 0; attempt < 20; attempt++)
        {
            using var begun = await BeginAsync(limiter);
            begun.ShouldNotBeNull();
        }
    }

    [Fact]
    public async Task With_all_places_in_progress_the_next_attempt_waits_for_one_to_be_given_back()
    {
        var limiter = new LoginAttemptLimiter(new ManualClock());
        var inProgress = await BeginManyAsync(limiter, 5);

        var next = BeginAsync(limiter);
        next.IsCompleted.ShouldBeFalse();
        inProgress[0].Dispose();

        (await next).ShouldNotBeNull();
    }

    // RN-12: the waiting ones must not add up to more than five checked passwords.
    [Fact]
    public async Task The_attempts_waiting_are_rejected_when_the_ones_in_progress_fail()
    {
        var limiter = new LoginAttemptLimiter(new ManualClock());
        var inProgress = await BeginManyAsync(limiter, 5);
        var waiting = Enumerable.Range(0, 7).Select(_ => BeginAsync(limiter)).ToList();

        foreach (var attempt in inProgress)
        {
            waiting.ShouldAllBe(task => !task.IsCompleted);
            attempt.Fail();
            attempt.Dispose();
        }

        (await Task.WhenAll(waiting)).ShouldAllBe(attempt => attempt == null);
    }

    [Fact]
    public async Task The_wait_for_a_place_is_bounded()
    {
        var limiter = new LoginAttemptLimiter(TimeProvider.System, TimeSpan.FromMilliseconds(50));
        await BeginManyAsync(limiter, 5);

        (await BeginAsync(limiter)).ShouldBeNull();
    }

    [Fact]
    public async Task The_wait_for_a_place_can_be_cancelled()
    {
        var limiter = new LoginAttemptLimiter(new ManualClock());
        await BeginManyAsync(limiter, 5);
        using var cancellation = new CancellationTokenSource();

        var next = limiter.BeginAsync("origin", cancellation.Token);
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => next);
    }

    // A limit on the test itself, so that a place never given back shows up as a failure.
    private static Task<ILoginAttempt?> BeginAsync(LoginAttemptLimiter limiter) =>
        limiter.BeginAsync("origin", CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30));

    private static async Task<List<ILoginAttempt>> BeginManyAsync(LoginAttemptLimiter limiter, int times)
    {
        var attempts = new List<ILoginAttempt>();
        for (var attempt = 0; attempt < times; attempt++)
        {
            attempts.Add((await BeginAsync(limiter)).ShouldNotBeNull());
        }

        return attempts;
    }

    private static async Task FailTimesAsync(LoginAttemptLimiter limiter, int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            using var begun = await BeginAsync(limiter);
            begun.ShouldNotBeNull().Fail();
        }
    }
}
