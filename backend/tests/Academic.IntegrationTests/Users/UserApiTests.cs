using System.Net;
using System.Text.Json;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Users;

// In the seed: user 1 is the administrator, 2 is Ana (teacher 1) and 3 is Luis (teacher 2).
[Trait("HU", "BE-USU-01")]
public sealed class UserApiTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const string Url = "/api/usuarios";
    private const string DuplicateEmail = "El correo ya está registrado.";
    private const string TeacherTaken = "El profesor ya está vinculado a otro usuario.";
    private const string OwnAccount = "No puede modificar su propio rol ni desactivarse.";
    private const string Missing = "El registro ya no existe.";
    private const string EmailMessage = "Ingrese un correo válido.";
    private const string PasswordMessage = "La contraseña debe tener entre 8 y 64 caracteres, con letras y números.";
    private const string RoleMessage = "Seleccione un rol.";
    private const string LinkMessage = "Seleccione el profesor vinculado.";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _admin = null!;

    public async Task InitializeAsync()
    {
        _factory = AuthApi.Create(database.ConnectionString);
        _client = _factory.CreateBrowser();
        _admin = await _client.SignInAsync(AuthApi.Admin);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    // Row 5 of the decision table.
    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/1")]
    [InlineData("POST", "")]
    [InlineData("PUT", "/2")]
    [InlineData("PATCH", "/1/estado")]
    public async Task A_teacher_is_forbidden_and_a_visitor_has_no_session(string method, string path)
    {
        var teacher = await _client.SignInAsync(AuthApi.Teacher);
        var body = new { correo = "intruso@colegio.edu.co", contrasena = "Clave1234", rol = "Administrador", activo = false };

        var asTeacher = await _client.SendJsonAsync(new HttpMethod(method), Url + path, teacher, body);
        using var anonymous = new HttpRequestMessage(new HttpMethod(method), Url + path);
        var asVisitor = await _client.SendAsync(anonymous);

        await asTeacher.ShouldBeProblemAsync(HttpStatusCode.Forbidden, "No tiene permisos para realizar esta acción.");
        asVisitor.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await CountAsync("?busqueda=intruso")).ShouldBe(0);
        (await ReadAsync(1)).GetProperty("activo").GetBoolean().ShouldBeTrue();
    }

    // Scenario 1 @RN-15
    [Fact]
    public async Task A_teacher_account_is_created_with_a_bcrypt_hash_that_is_never_answered()
    {
        var teacher = await NewTeacherAsync("Marta Gil");

        var response = await CreateAsync("  Marta@Colegio.edu.co ", "Profesor", teacher);

        var created = await response.ReadJsonAsync(HttpStatusCode.Created);
        var id = created.GetProperty("id").GetInt32();
        created.EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "correo", "rol", "idProfesor", "nombreProfesor", "activo"]);
        created.GetProperty("correo").GetString().ShouldBe("marta@colegio.edu.co");
        created.GetProperty("rol").GetString().ShouldBe("Profesor");
        created.GetProperty("nombreProfesor").GetString().ShouldBe("Marta Gil");
        created.GetProperty("activo").GetBoolean().ShouldBeTrue();
        response.Headers.Location.ShouldNotBeNull().AbsolutePath.ShouldBe($"{Url}/{id}");
        var hash = await HashOfAsync(id);
        hash.ShouldMatch(@"^\$2[aby]\$12\$");
        BCrypt.Net.BCrypt.Verify("Clave1234", hash).ShouldBeTrue();
    }

    [Fact]
    public async Task The_list_searches_and_orders_by_email_without_any_hash()
    {
        var response = await _client.SendJsonAsync(
            HttpMethod.Get, $"{Url}?busqueda=colegio&ordenarPor=correo&direccion=desc", _admin);

        var text = await response.Content.ReadAsStringAsync();
        text.ShouldNotContain("$2");
        text.ShouldNotContain("contrasena", Case.Insensitive);
        var emails = (await response.ReadJsonAsync(HttpStatusCode.OK)).GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("correo").GetString()!).ToList();
        emails.ShouldBe(emails.OrderDescending(StringComparer.Ordinal));
        emails.ShouldContain(AuthApi.Admin);
        (await CountAsync("?busqueda=LUIS@")).ShouldBe(1);
        (await CountAsync("?busqueda=%25")).ShouldBe(0);
    }

    [Fact]
    public async Task The_list_orders_by_role_and_refuses_any_other_field()
    {
        var byRole = await (await _client.SendJsonAsync(HttpMethod.Get, $"{Url}?ordenarPor=rol&direccion=desc", _admin))
            .ReadJsonAsync(HttpStatusCode.OK);
        var other = await _client.SendJsonAsync(HttpMethod.Get, $"{Url}?ordenarPor=contrasenaHash", _admin);

        byRole.GetProperty("items")[0].GetProperty("rol").GetString().ShouldBe("Profesor");
        await other.ShouldBeFieldErrorAsync("ordenarPor", "Solo se puede ordenar por correo, rol o id.");
    }

    // Scenario 2 @RN-13
    [Fact]
    public async Task A_repeated_email_is_a_conflict_whatever_its_case()
    {
        var created = await CreateAsync("ANA@colegio.edu.co");
        var edited = await UpdateAsync(3, AuthApi.Admin.ToUpperInvariant(), "Profesor", teacher: 2);

        await created.ShouldBeProblemAsync(HttpStatusCode.Conflict, DuplicateEmail);
        await edited.ShouldBeProblemAsync(HttpStatusCode.Conflict, DuplicateEmail);
    }

    [Fact]
    public async Task Two_equal_emails_at_once_leave_one_created_and_one_conflict()
    {
        for (var round = 0; round < 3; round++)
        {
            var email = $"doble{round}@colegio.edu.co";

            var responses = await Task.WhenAll(CreateAsync(email), CreateAsync(email));

            responses.Select(response => response.StatusCode)
                .ShouldBe([HttpStatusCode.Created, HttpStatusCode.Conflict], ignoreOrder: true);
        }
    }

    // RN-15
    [Fact]
    public async Task A_teacher_has_at_most_one_account()
    {
        var created = await CreateAsync("otra.ana@colegio.edu.co", "Profesor", 1);
        var edited = await UpdateAsync(3, "luis@colegio.edu.co", "Profesor", teacher: 1);

        await created.ShouldBeProblemAsync(HttpStatusCode.Conflict, TeacherTaken);
        await edited.ShouldBeProblemAsync(HttpStatusCode.Conflict, TeacherTaken);
    }

    [Theory]
    [InlineData("Profesor", null, LinkMessage)]
    [InlineData("Profesor", 999999, LinkMessage)]
    [InlineData("Administrador", 1, "Un administrador no admite profesor vinculado.")]
    public async Task A_wrong_link_is_reported_on_its_field(string role, int? teacher, string message)
    {
        var response = await CreateAsync("vinculo@colegio.edu.co", role, teacher);

        await response.ShouldBeFieldErrorAsync("idProfesor", message);
    }

    // Scenario 4 @RN-14
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abcdefgh")]
    [InlineData("12345678")]
    [InlineData("Abc1234")]
    [InlineData("Contraseña1")]
    [InlineData("Clave\u00001234")]
    [InlineData("a1234567890123456789012345678901234567890123456789012345678901234")]
    public async Task A_weak_password_is_refused(string? password)
    {
        var response = await CreateAsync("debil@colegio.edu.co", password: password);

        await response.ShouldBeFieldErrorAsync("contrasena", PasswordMessage);
        (await CountAsync("?busqueda=debil")).ShouldBe(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sin-arroba")]
    [InlineData("dos@@colegio.edu.co")]
    [InlineData("con espacio@colegio.edu.co")]
    [InlineData("peña@colegio.edu.co")]
    public async Task A_badly_formed_email_is_refused(string? email)
    {
        var response = await CreateAsync(email);

        await response.ShouldBeFieldErrorAsync("correo", EmailMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Director")]
    [InlineData("1")]
    public async Task The_role_is_one_of_the_two(string? role)
    {
        var response = await CreateAsync("rol@colegio.edu.co", role);

        await response.ShouldBeFieldErrorAsync("rol", RoleMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Editing_without_a_password_keeps_it(string? password)
    {
        var id = await NewUserAsync($"conserva{password is null}@colegio.edu.co");
        var before = await HashOfAsync(id);

        var response = await UpdateAsync(id, $"renombrado{password is null}@colegio.edu.co", password: password);

        (await response.ReadJsonAsync(HttpStatusCode.OK)).GetProperty("correo").GetString()
            .ShouldBe($"renombrado{password is null}@colegio.edu.co".ToLowerInvariant());
        (await HashOfAsync(id)).ShouldBe(before);
    }

    [Fact]
    public async Task Editing_with_a_password_replaces_it_and_checks_it()
    {
        var id = await NewUserAsync("cambia@colegio.edu.co");

        var weak = await UpdateAsync(id, "cambia@colegio.edu.co", password: "abcdefgh");
        var strong = await UpdateAsync(id, "cambia@colegio.edu.co", password: "Nueva5678");

        await weak.ShouldBeFieldErrorAsync("contrasena", PasswordMessage);
        strong.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await _client.LoginAsync("cambia@colegio.edu.co", "Nueva5678")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Changing_the_role_to_administrator_drops_the_link_and_applies_to_the_open_session()
    {
        var teacher = await NewTeacherAsync("Nora Paz");
        var id = await NewUserAsync("nora@colegio.edu.co", "Profesor", teacher);
        var session = SessionTokenOf(await _client.LoginAsync("nora@colegio.edu.co", "Clave1234"));

        var response = await UpdateAsync(id, "nora@colegio.edu.co", "Administrador");

        var updated = await response.ReadJsonAsync(HttpStatusCode.OK);
        updated.GetProperty("idProfesor").ValueKind.ShouldBe(JsonValueKind.Null);
        // RN-16: the role is read on every request.
        (await _client.SendJsonAsync(HttpMethod.Get, Url, session)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // RN-16
    [Fact]
    public async Task A_deactivated_user_is_out_at_once_and_back_once_activated()
    {
        var id = await NewUserAsync("fuera@colegio.edu.co");
        var session = SessionTokenOf(await _client.LoginAsync("fuera@colegio.edu.co", "Clave1234"));

        var deactivated = await SetActiveAsync(id, false);
        var rejected = await _client.SendJsonAsync(HttpMethod.Get, "/api/notas", session);
        var activated = await SetActiveAsync(id, true);
        var accepted = await _client.SendJsonAsync(HttpMethod.Get, "/api/notas", session);

        deactivated.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        rejected.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        activated.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        accepted.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_status_has_to_be_stated()
    {
        var response = await _client.SendJsonAsync(HttpMethod.Patch, $"{Url}/2/estado", _admin, new { });

        await response.ShouldBeFieldErrorAsync("activo", "Indique si el usuario queda activo.");
        (await ReadAsync(2)).GetProperty("activo").GetBoolean().ShouldBeTrue();
    }

    // Scenario 3 @RN-17
    [Fact]
    public async Task An_administrator_cannot_deactivate_or_demote_themselves()
    {
        var deactivated = await SetActiveAsync(1, false);
        var demoted = await UpdateAsync(1, AuthApi.Admin, "Profesor", teacher: await NewTeacherAsync("Sin Cuenta"));

        await deactivated.ShouldBeProblemAsync(HttpStatusCode.Conflict, OwnAccount);
        await demoted.ShouldBeProblemAsync(HttpStatusCode.Conflict, OwnAccount);
        var stored = await ReadAsync(1);
        stored.GetProperty("activo").GetBoolean().ShouldBeTrue();
        stored.GetProperty("rol").GetString().ShouldBe("Administrador");
    }

    [Fact]
    public async Task An_administrator_may_edit_the_rest_of_their_account()
    {
        var response = await UpdateAsync(1, AuthApi.Admin, "Administrador");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await SetActiveAsync(1, true)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task A_user_that_does_not_exist_answers_404()
    {
        var read = await _client.SendJsonAsync(HttpMethod.Get, $"{Url}/999999", _admin);
        var edited = await UpdateAsync(999999, "nadie@colegio.edu.co");
        var toggled = await SetActiveAsync(999999, false);

        await read.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
        await edited.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
        await toggled.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
    }

    private static string SessionTokenOf(HttpResponseMessage response) => AuthApi.SessionToken(response);

    private Task<HttpResponseMessage> CreateAsync(
        string? email, string? role = "Administrador", int? teacher = null, string? password = "Clave1234") =>
        _client.SendJsonAsync(
            HttpMethod.Post, Url, _admin,
            new { correo = email, contrasena = password, rol = role, idProfesor = teacher });

    private Task<HttpResponseMessage> UpdateAsync(
        int id, string email, string role = "Administrador", int? teacher = null, string? password = null) =>
        _client.SendJsonAsync(
            HttpMethod.Put, $"{Url}/{id}", _admin,
            new { correo = email, contrasena = password, rol = role, idProfesor = teacher });

    private Task<HttpResponseMessage> SetActiveAsync(int id, bool active) =>
        _client.SendJsonAsync(HttpMethod.Patch, $"{Url}/{id}/estado", _admin, new { activo = active });

    private async Task<int> NewUserAsync(string email, string role = "Administrador", int? teacher = null) =>
        (await (await CreateAsync(email, role, teacher)).ReadJsonAsync(HttpStatusCode.Created))
        .GetProperty("id").GetInt32();

    private async Task<int> NewTeacherAsync(string name) =>
        (await (await _client.SendJsonAsync(HttpMethod.Post, "/api/profesores", _admin, new { nombre = name }))
            .ReadJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetInt32();

    private async Task<JsonElement> ReadAsync(int id) =>
        await (await _client.SendJsonAsync(HttpMethod.Get, $"{Url}/{id}", _admin)).ReadJsonAsync(HttpStatusCode.OK);

    private async Task<int> CountAsync(string query) =>
        (await (await _client.SendJsonAsync(HttpMethod.Get, Url + query, _admin)).ReadJsonAsync(HttpStatusCode.OK))
        .GetProperty("totalRegistros").GetInt32();

    private async Task<string> HashOfAsync(int id)
    {
        await using var connection = new Npgsql.NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(
            "SELECT \"contrasenaHash\" FROM \"Usuario\" WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        return (string)(await command.ExecuteScalarAsync())!;
    }
}
