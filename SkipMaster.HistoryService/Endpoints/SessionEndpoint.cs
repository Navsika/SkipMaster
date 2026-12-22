using HistoryService.Contract;

namespace HistoryService;

public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this WebApplication app)
    {
        app.MapPost("/sessions", async (CreateSessionRequest request, HistorySessions sessions, CancellationToken ct) =>
            Results.Ok(await sessions.CreateAsync(request, ct)));

        app.MapGet("sessions/latest", async (HistorySessions sessions, CancellationToken ct) =>
        {
            var session = await sessions.LoadAsync(null, ct);
            return session is null ? Results.NotFound() : Results.Ok(session);
        });

        app.MapGet("/sessions/{id:guid}", async (Guid id, HistorySessions sessions, CancellationToken ct) =>
            Results.Ok(await sessions.LoadAsync(id, ct)));

        app.MapGet("/sessions/{id:guid}/days", async (Guid id, HistorySessions sessions, CancellationToken ct) =>
            Results.Ok(await sessions.GetDaysAsync(id, ct)));

        app.MapPost("/sessions/{id:guid}/complete-day", async (Guid id, CompleteDayRequest request,
            HistorySessions sessions, CancellationToken ct) =>
            Results.Ok(await sessions.CompleteDayAsync(id, request.Day, ct)));        
    }
}
