using Microsoft.EntityFrameworkCore;
using Npgsql;
using HistoryService.Contract;

namespace HistoryService;

public sealed class HistoryRepository(HistoryDbContext db)
{
    public async Task<bool> IsDayReadyAsync(Guid id, int day, CancellationToken ct)
    {
        var subjects = await db.Entries.AsNoTracking()
            .Where(e => e.SessionId == id && e.Day == day)
            .OrderBy(e => e.Subject)
            .Select(e => e.Subject)
            .ToArrayAsync(ct);
        return subjects.SequenceEqual(Subjects.All);
    }

    public async Task<AttendanceDecisionResult[]> GetRangeAsync(Guid id, int fromDay, int toDay, CancellationToken ct)
    {
        var entries = await db.Entries
            .AsNoTracking()
            //мы только читаем дешевле не отслеживать изменения
            .Where(e => e.SessionId == id && e.Day >= fromDay && e.Day < toDay)
            .OrderBy(e => e.Day)
            .ThenBy(e => e.Subject)
            .ToArrayAsync(ct);

        return entries.Select(e => e.ToResult()).ToArray();
    }

    public async Task RecordAsync(AttendanceDecisionResult result, CancellationToken ct)
    //идемпотентное сохранение
    {
        var saved = await FindSubjectAsync(result.SessionId, result.Day, result.Subject, ct);
        if (saved is not null)
            { CheckSame(saved, result); return; }
        
        db.Entries.Add(new HistoryEntry
        {
            SessionId = result.SessionId,
            Day = result.Day,
            Subject = result.Subject,
            Attended = result.Attended,
            Asked = result.Asked
        });

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: "23505" })
        {
            db.ChangeTracker.Clear();
            saved = await FindSubjectAsync(result.SessionId, result.Day, result.Subject, ct);
            if (saved is null) throw;
            CheckSame (saved, result);
        }
    }

    public async Task<PreviousDayResult> PreviousAsync(Guid id, int day, CancellationToken ct)
    {
        if (day == 0)
            return new (-1, new bool[Subjects.Count]);
        
        var entries = await db.Entries
            .AsNoTracking()
            .Where(e => e.SessionId == id && e.Day == day - 1)
            .OrderBy(e => e.Subject)
            .ToArrayAsync(ct);
        
        if (!entries.Select(e => e.Subject).SequenceEqual(Subjects.All))
            throw new ServiceException(409, "Вчерашний день еще не записан");
        return new PreviousDayResult(day - 1, entries.Select(e => e.Asked).ToArray());
    }

    private async Task<AttendanceDecisionResult?> FindSubjectAsync(Guid id, int day, Subject subject, CancellationToken ct) =>
        (await db.Entries
                .AsNoTracking()
                .SingleOrDefaultAsync(e => e.SessionId == id && e.Day == day && e.Subject == subject, ct))?.ToResult();

    private static void CheckSame(AttendanceDecisionResult saved, AttendanceDecisionResult result)
    {
        if (saved != result) throw new ServiceException(409, "Этот результат сохранён с другими данными");
    }
}
