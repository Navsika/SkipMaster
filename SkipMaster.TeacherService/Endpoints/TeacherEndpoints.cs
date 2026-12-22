using TeacherService.Contracts;

namespace TeacherService;

public static class TeacherEndpoints
{
    public static void MapTeacherEndpoints(this WebApplication app)
    {
        app.MapPost("/sessions/{id:guid}", async (Guid id, TeacherEngine teacher, CancellationToken ct) =>
        {
            await teacher.CreateAsync(id, ct);
            return Results.NoContent();
        });

        app.MapPost("/sessions/{id:guid}/days/{day:int}",
            async (Guid id, int day, AttendanceDecisionRequest request, TeacherEngine teacher, CancellationToken ct) =>
                Results.Ok(await teacher.AttendanceAsync(id, day, request, ct)));
    }
}
