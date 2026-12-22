using System.Net.Http.Json;
using StudentClient.Contract;

namespace StudentClient;

public sealed class TeacherClient(HttpClient http)
{
    public async Task RegisterSessionAsync(Guid sessionId, CancellationToken ct)
    {
        using var response = await http.PostAsync($"sessions/{sessionId}", null, ct);
        await CheckResponseAsync(response, ct);
    }
    
    public async Task<AttendanceDecisionResult> AttendanceAsync(Guid sessionId, int day, bool attended, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"sessions/{sessionId}/days/{day}", 
            new AttendanceDecisionRequest(attended), ct);
        await CheckResponseAsync(response, ct);

        var result = await response.Content.ReadFromJsonAsync<AttendanceDecisionResult>(ct)
            ?? throw new InvalidOperationException("Преподаватель вернул пустой ответ");
        return result;
    }

    private static async Task CheckResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(ct)}",
                null, response.StatusCode);
    }
}