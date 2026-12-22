using System.Net;
using System.Net.Http.Json;
using StudentClient.Contract;

namespace StudentClient;

public sealed class HistoryClient(HttpClient http)
{
    public async Task<StudentSession> CreateAsync(int seed, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("sessions", new CreateSessionRequest(seed), ct);
        return await ReadAsync(response, ct);
    }

    public async Task<StudentSession?> LoadAsync(Guid? id, CancellationToken ct)
    {
        using var response = await http.GetAsync(id is null ? "sessions/latest" : $"sessions/{id}");
        return response.StatusCode == HttpStatusCode.NotFound ? null : await ReadAsync(response, ct);
    } 

    public async Task<StudentSession> CompleteDayAsync(Guid id, int day, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"sessions/{id}/complete-day", new CompleteDayRequest(day), ct);
        return await ReadAsync(response, ct);
    }

    public async Task<IReadOnlyList<StudentDay>> GetHistoryAsync(Guid id, CancellationToken ct)
    {
        using var response = await http.GetAsync(
            $"sessions/{id}/days",
            ct);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<StudentDay>>(ct)
            ?? throw new InvalidDataException("История вернула пустой список дней");
    }

    private static async Task<StudentSession> ReadAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}:{await response.Content.ReadAsStringAsync(ct)}", null, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<StudentSession>(ct)
            ?? throw new InvalidDataException("История вернула пустой ответ");
    }
}   
