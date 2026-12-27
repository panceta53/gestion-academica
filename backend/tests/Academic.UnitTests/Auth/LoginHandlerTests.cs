using Academic.Application;
using Academic.Application.Auth;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Results;
using Academic.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.UnitTests.Auth;

[Trait("HU", "BE-AUT-01")]
public class LoginHandlerTests
{
    private readonly FakeAuth _auth = new();

    [Fact]
    public async Task An_unknown_email_still_verifies_the_password()
    {
        var result = await LoginAsync("nobody@colegio.edu.co", "Demo1234");

        result.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.Unauthorized);
        _auth.Verifications.ShouldBe([("Demo1234", null)]);
    }

    [Fact]
    public async Task An_inactive_user_answers_like_a_wrong_password_after_verifying_it()
    {
        _auth.Account = _auth.Account with { IsActive = false };

        var inactive = await LoginAsync("ana@colegio.edu.co", "Demo1234");
        var wrong = await LoginAsync("ana@colegio.edu.co", "Wrong1234");

        inactive.Error.ShouldNotBeNull().Detail.ShouldBe(wrong.Error.ShouldNotBeNull().Detail);
        _auth.Verifications.Count.ShouldBe(2);
        _auth.Failures.ShouldBe(2);
    }

    [Fact]
    public async Task A_blocked_origin_is_rejected_without_looking_at_the_credentials()
    {
        _auth.Blocked = true;

        var result = await LoginAsync("ana@colegio.edu.co", "Demo1234");

        result.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.TooManyRequests);
        _auth.Verifications.ShouldBeEmpty();
    }

    [Fact]
    public async Task Valid_credentials_answer_the_token_and_the_user_without_counting_a_failure()
    {
        var result = await LoginAsync(" ANA@Colegio.edu.co ", "Demo1234");

        result.Value.Token.Value.ShouldBe("token-7");
        result.Value.User.ShouldBe(new SessionUser(7, "ana@colegio.edu.co", UserRole.Teacher, 1, "Ana Torres"));
        _auth.Failures.ShouldBe(0);
    }

    [Fact]
    public void A_printed_command_does_not_show_the_password() =>
        new LoginCommand("ana@colegio.edu.co", "Demo1234", "origin").ToString().ShouldNotBeNull().ShouldNotContain("Demo1234");

    private async Task<Result<LoginResult>> LoginAsync(string email, string password)
    {
        await using var services = new ServiceCollection()
            .AddApplication()
            .AddSingleton<IUserAccounts>(_auth)
            .AddSingleton<IPasswordHasher>(_auth)
            .AddSingleton<ITokenIssuer>(_auth)
            .AddSingleton<ILoginAttemptLimiter>(_auth)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<LoginCommand, LoginResult>>()
            .HandleAsync(new LoginCommand(email, password, "origin"));
    }

    private sealed class FakeAuth : IUserAccounts, IPasswordHasher, ITokenIssuer, ILoginAttemptLimiter
    {
        public UserAccount Account { get; set; } =
            new(7, "ana@colegio.edu.co", "hash-of-Demo1234", UserRole.Teacher, 1, "Ana Torres", IsActive: true);

        public bool Blocked { get; set; }

        public int Failures { get; private set; }

        public List<(string Password, string? Hash)> Verifications { get; } = [];

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(email == Account.Email ? Account : null);

        public Task<UserAccount?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(id == Account.Id ? Account : null);

        public string Hash(string password) => $"hash-of-{password}";

        public bool Verify(string password, string? hash)
        {
            Verifications.Add((password, hash));
            return hash == Hash(password);
        }

        public SessionToken Issue(int userId) => new($"token-{userId}", DateTimeOffset.UnixEpoch);

        public Task<ILoginAttempt?> BeginAsync(string origin, CancellationToken cancellationToken) =>
            Task.FromResult<ILoginAttempt?>(Blocked ? null : new Attempt(this));

        private sealed class Attempt(FakeAuth owner) : ILoginAttempt
        {
            public void Fail() => owner.Failures++;

            public void Dispose()
            {
            }
        }
    }
}
