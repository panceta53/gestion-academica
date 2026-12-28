using System.Text.Json;

namespace Academic.IntegrationTests.Grades;

// In the seed, teacher 1 (Ana) and teacher 2 (Luis) have 60 grades each.
internal static class GradeApi
{
    public const string Url = "/api/notas";
    public const string Forbidden = "No tiene permisos para realizar esta acción.";
    public const string Missing = "El registro ya no existe.";
    public const int Ana = 1;
    public const int Luis = 2;

    public static int Total(this JsonElement page) => page.GetProperty("totalRegistros").GetInt32();

    public static IReadOnlyList<JsonElement> Items(this JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray()];
}
