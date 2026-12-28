using Academic.Application.Users;
using Academic.Domain.Users;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Users;

/// <summary>
/// The last active administrator. The API cannot provoke it one request at a time, because whoever asks is
/// an administrator and RN-17 keeps them; it takes two of them removing each other at once.
/// </summary>
[Trait("HU", "BE-USU-01")]
public sealed class UserStoreTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const int First = 1;

    private WebApplicationFactory<Program> _factory = null!;
    private int _second;

    public async Task InitializeAsync()
    {
        _factory = AuthApi.Create(database.ConnectionString);
        var (_, id) = await WithStoreAsync(store => store.AddAsync(
            new User($"{Guid.NewGuid():N}@colegio.edu.co", "hash", UserRole.Administrator, null), default));
        _second = id;
        await OnlyTheseTwoAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task The_last_active_administrator_cannot_be_deactivated_or_demoted()
    {
        await WithStoreAsync(store => store.SetActiveAsync(_second, false, default));

        var deactivated = await WithStoreAsync(store => store.SetActiveAsync(First, false, default));
        var demoted = await WithStoreAsync(store => store.UpdateAsync(First, Demotion(First), default));

        deactivated.ShouldBe(UserWrite.LastAdministrator);
        demoted.ShouldBe(UserWrite.LastAdministrator);
        var stored = await WithStoreAsync(store => store.FindAsync(First, default));
        stored!.IsActive.ShouldBeTrue();
        stored.Role.ShouldBe(UserRole.Administrator);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Two_administrators_removing_each_other_at_once_leave_one(bool demoting)
    {
        for (var round = 0; round < 20; round++)
        {
            await OnlyTheseTwoAsync();

            var outcomes = await Task.WhenAll(Remove(First, demoting), Remove(_second, demoting));

            outcomes.ShouldBe([UserWrite.Saved, UserWrite.LastAdministrator], ignoreOrder: true);
        }

        Task<UserWrite> Remove(int id, bool demote) => Task.Run(() => WithStoreAsync(store => demote
            ? store.UpdateAsync(id, Demotion(id), default)
            : store.SetActiveAsync(id, false, default)));
    }

    // To a teacher of its own, since each teacher has at most one account.
    private static UserChanges Demotion(int id) =>
        new($"demoted{id}@colegio.edu.co", UserRole.Teacher, id == First ? 101 : 102, null);

    private Task OnlyTheseTwoAsync() => database.ExecuteAsync(
        $"""
        INSERT INTO "Profesor" (id, nombre) OVERRIDING SYSTEM VALUE VALUES (101, 'Uno Libre'), (102, 'Dos Libre')
        ON CONFLICT DO NOTHING;
        UPDATE "Usuario" SET activo = false WHERE id NOT IN ({First}, {_second});
        UPDATE "Usuario" SET activo = true, rol = 'Administrador', "idProfesor" = NULL WHERE id IN ({First}, {_second});
        """);

    private async Task<T> WithStoreAsync<T>(Func<IUserStore, Task<T>> action)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<IUserStore>());
    }
}
