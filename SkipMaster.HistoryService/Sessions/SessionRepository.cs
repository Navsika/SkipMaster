using Microsoft.EntityFrameworkCore;

namespace HistoryService;

// только хранение
public sealed class SessionRepository(HistoryDbContext db)
{
    public Task<SessionState?> FindAsync(Guid id, CancellationToken ct) =>
        db.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct);

    public Task<SessionState?> LatestAsync(int semesterDays, CancellationToken ct) =>
        db.Sessions.AsNoTracking().Where(s => !s.IsExpelled && s.CurrentDay < semesterDays)
            .OrderByDescending(s => s.UpdatedAt).ThenBy(s => s.Id).FirstOrDefaultAsync(ct);

    public async Task CreateAsync(SessionState session, CancellationToken ct)
    {
        db.Sessions.Add(session);
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }

    public async Task SaveAsync(SessionState session, CancellationToken ct)
    {
        db.Sessions.Update(session);
        // день может быть завершён только один раз, даже при двух одновременных запросах
        db.Entry(session).Property(s => s.CurrentDay).OriginalValue = session.CurrentDay - 1;
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }
}
