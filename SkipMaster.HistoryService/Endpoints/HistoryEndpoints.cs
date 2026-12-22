using HistoryService.Contract;

namespace HistoryService;

public static class HistoryEndpoints
{
    public static void MapHistoryEndpoints(this WebApplication app)
    {
        app.MapGet("/sessions/{id:guid}/entries", 
            async (Guid id, int fromDay, int toDay, HistoryRepository repository, CancellationToken ct) => 
                Results.Ok(await repository.GetRangeAsync(id, fromDay, toDay, ct)));

        app.MapGet("/sessions/{id:guid}/yesterday", async (Guid id, int day, HistoryRepository repository, CancellationToken ct) =>
            Results.Ok(await repository.PreviousAsync(id, day, ct)));
    }
}