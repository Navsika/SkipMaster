using Microsoft.EntityFrameworkCore;
using HistoryService.Contract;

namespace HistoryService;

public sealed class HistorySessions(SessionRepository repository, HistoryRepository history)
{
    private const int Days = 100;
    public async Task<StudentSession> CreateAsync(CreateSessionRequest request, CancellationToken ct)
    {
        var session = new SessionState
        {
            Id = Guid.NewGuid(),
            Seed = request.Seed ?? Random.Shared.Next(),
            UpdatedAt = DateTime.UtcNow
        };
        await repository.CreateAsync(session, ct);
        return Snapshot(session);
    }

    public async Task<StudentSession?> LoadAsync(Guid? id, CancellationToken ct)
    {
        // если явно не передаем id то берем последнюю версию
        var session = id is not null ? await RequireAsync(id.Value, ct)
            : await repository.LatestAsync(Days, ct);
        return session is null ? null : Snapshot(session);
    }

    public async Task<StudentDay[]> GetDaysAsync(Guid id, CancellationToken ct)
    {
        var session = await RequireAsync(id, ct);
        var records = await history.GetRangeAsync(id, 0, session.CurrentDay, ct);
        var days = records.GroupBy(e => e.Day).ToArray();

        return days.Select(day => new StudentDay(day.Key, day.Select(e => e.Attended).ToArray(), day.Select(e => e.Asked).ToArray())).ToArray();
    }

    public async Task<StudentSession> CompleteDayAsync(Guid id, int day, CancellationToken ct)
    {
        var session = await RequireAsync(id, ct);
        if (day == session.CurrentDay - 1 && session.CurrentDay > 0)
            return Snapshot(session);
        
        if (session.IsExpelled || session.CurrentDay >= Days || day != session.CurrentDay)
            throw new ServiceException(409, "Семестр завершен или указан неверный день");

        var records = await history.GetRangeAsync(id, day, day + 1, ct);
        if (!records.Select(e => e.Subject).SequenceEqual(Subjects.All))
            throw new ServiceException(409, "В истории ещё нет всех шести ответов за день");
        
        session.IsExpelled = records.Any(e => !e.Attended && e.Asked);
        session.TotalPleasure = session.IsExpelled ? 0 : session.TotalPleasure + 1 + records.Count(e => !e.Attended);
        session.CurrentDay++;
        session.UpdatedAt = DateTime.UtcNow;
        try { await repository.SaveAsync(session, ct); }
        catch (DbUpdateConcurrencyException)
        {
            var saved = await RequireAsync(id, ct);
            if (saved.CurrentDay == day + 1) return Snapshot(saved);
            throw new ServiceException(409, "Состояние семестра изменилось");
        }
        return Snapshot(session);
    }

    private static StudentSession Snapshot(SessionState session) =>
        new(session.Id, session.Seed, session.CurrentDay, session.TotalPleasure, session.IsExpelled);

    private async Task<SessionState> RequireAsync(Guid id, CancellationToken ct)
    {
        return await repository.FindAsync(id, ct) ?? throw new ServiceException(404, "Сессия не найдена");
    }
}
