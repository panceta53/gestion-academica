using System.Globalization;
using System.Text.Json.Serialization;
using Academic.Application.Grades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Academic.Api.Controllers;

// The names on the wire are the ones of docs/CONTRATOS.yaml.

/// <summary>A grade to store. Everything is nullable so the validator reports what is missing.</summary>
public sealed class GradeRequest
{
    [JsonPropertyName("nombre")]
    public string? Name { get; init; }

    [JsonPropertyName("idEstudiante")]
    public int? StudentId { get; init; }

    /// <summary>Required for the administrator; for a teacher it comes from the session.</summary>
    [JsonPropertyName("idProfesor")]
    public int? TeacherId { get; init; }

    // Read from the JSON text straight into a decimal: it is never a floating point number.
    [JsonPropertyName("valor")]
    public decimal? Value { get; init; }
}

/// <summary>The filters only the list of grades has.</summary>
public sealed class GradeFilters
{
    [FromQuery(Name = "idEstudiante")]
    public int? StudentId { get; init; }

    [FromQuery(Name = "idProfesor")]
    public int? TeacherId { get; init; }

    /// <summary>Lowest value listed, inclusive.</summary>
    [FromQuery(Name = "valorMin")]
    [ModelBinder(typeof(GradeBoundBinder))]
    public decimal? MinimumValue { get; init; }

    /// <summary>Highest value listed, inclusive.</summary>
    [FromQuery(Name = "valorMax")]
    [ModelBinder(typeof(GradeBoundBinder))]
    public decimal? MaximumValue { get; init; }
}

/// <summary>
/// Reads a bound with a point as its only separator. The default binder also takes a comma, as a
/// thousands separator, which would turn "0,05" into 5.
/// </summary>
internal sealed class GradeBoundBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (!string.IsNullOrEmpty(text))
        {
            if (decimal.TryParse(
                text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var bound))
            {
                bindingContext.Result = ModelBindingResult.Success(bound);
            }
            else
            {
                bindingContext.ModelState.AddModelError(bindingContext.ModelName, GradeDraft.ValueMessage);
            }
        }

        return Task.CompletedTask;
    }
}

public sealed record GradeResponse(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("nombre")] string Name,
    [property: JsonPropertyName("idProfesor")] int TeacherId,
    [property: JsonPropertyName("nombreProfesor")] string TeacherName,
    [property: JsonPropertyName("idEstudiante")] int StudentId,
    [property: JsonPropertyName("nombreEstudiante")] string StudentName,
    [property: JsonPropertyName("valor")] decimal Value)
{
    public static GradeResponse From(GradeDetails grade) => new(
        grade.Id, grade.Name, grade.TeacherId, grade.TeacherName, grade.StudentId, grade.StudentName, grade.Value);
}
