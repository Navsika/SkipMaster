using Microsoft.EntityFrameworkCore;
using TeacherService.Contracts;

namespace TeacherService;

public sealed class TeacherRepository(TeacherDbContext db)
{
    public async Task<TeacherSession?> GetTeacherSessionAsync(Guid id, Subject subject, CancellationToken ct)
    {
        return await db.Sessions.SingleOrDefaultAsync(s => s.SessionId == id && s.Subject == subject, ct);
    }

    public async Task<TeacherAnswer?> FindAnswerAsync(Guid id, Subject subject, int day, CancellationToken ct)
    {
        return await db.Answers
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.SessionId == id && a.Subject == subject && a.Day == day, ct);
    }

    public async Task CreateTeacherSessionAsync(TeacherSession session, CancellationToken ct)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveAnswerAsync(TeacherSession session, TeacherAnswer answer,
        long randomPosition, CancellationToken ct)
    {
        session.RandomPosition = randomPosition;
        db.Answers.Add(answer);
        await db.SaveChangesAsync(ct);
    }
}
