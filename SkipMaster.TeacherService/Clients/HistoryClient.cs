using TeacherService.Contracts;

namespace TeacherService;

public interface IResultPublisher
{
    Task PublishAsync(AttendanceDecisionResult result, CancellationToken ct);
}

public sealed class HistoryClient(HttpClient http)
{
    public async Task<bool[]> PreviousAsync(Guid id, int day, CancellationToken ct)
    {
        using var response = await http.GetAsync($"sessions/{id}/yesterday?day={day}", ct);
        await CheckAsync(response, ct);
        var prev = await response.Content.ReadFromJsonAsync<PreviousDayResult>(ct);
        if (prev is null)
            throw new ServiceException(502, "Некорректный вчерашний день");
        return prev.Asked;
    }

    private static async Task CheckAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
            throw new ServiceException((int)response.StatusCode, $"История: {await response.Content.ReadAsStringAsync(ct)}");
    }
}
