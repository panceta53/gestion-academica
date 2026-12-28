using Academic.Application.Auth;
using Academic.Application.Common.Results;
using Academic.Domain.Users;

namespace Academic.Application.Grades;

/// <summary>
/// Which grades the user of the request may read and write (RN-07). The teacher always comes from the
/// account of the session, never from the request.
/// </summary>
internal static class GradeAccess
{
    // Ids start at 1: a teacher account without a teacher owns nothing.
    private const int NoTeacher = 0;

    public static ResultError Forbidden { get; } =
        ResultError.Forbidden("No tiene permisos para realizar esta acción.");

    public static ResultError Missing { get; } = ResultError.NotFound("El registro ya no existe.");

    /// <summary>The teacher the user is limited to, or <see langword="null"/> for every teacher.</summary>
    public static int? OwnerScope(this ICurrentUser user) =>
        user.Role == UserRole.Administrator ? null : user.TeacherId ?? NoTeacher;

    public static bool MayUseTeacher(this ICurrentUser user, int teacherId) =>
        user.OwnerScope() is not { } owner || (owner != NoTeacher && owner == teacherId);

    public static bool OwnsNothing(this ICurrentUser user) => user.OwnerScope() == NoTeacher;
}
