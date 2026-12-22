using TeacherService.Contracts;

namespace TeacherService;

public sealed record TeacherOptions(Subject Subject, int? Seed);

public sealed class TeacherEngine(TeacherOptions options, 
    TeacherRepository repository,
    HistoryClient history, 
    IResultPublisher publisher, 
    TeacherSessionLocks locks)
{
    public async Task CreateAsync(Guid id, CancellationToken ct)
    {
        var gate = locks.Get(id);
        await gate.WaitAsync(ct);

        try
        {
            var saved = await repository.GetTeacherSessionAsync(id, options.Subject, ct);

            if (saved is not null) { CheckSubject(saved); return; }

            var random = new TeacherRandom(options.Seed ?? Random.Shared.Next());
            var rule = TeacherRule.Create(random);

            await repository.CreateTeacherSessionAsync(new TeacherSession
            {
                SessionId = id, 
                Subject = options.Subject, 
                Seed = random.Seed, 
                RandomPosition = random.Position,
                Kind = rule.Kind,
                 A = rule.A, 
                 B = rule.B
            }, ct);
        }
        finally { gate.Release(); }
    }

    public async Task<AttendanceDecisionResult> AttendanceAsync(Guid id, int day, AttendanceDecisionRequest request, CancellationToken ct)
    {
        var gate = locks.Get(id);
        await gate.WaitAsync(ct);
        try
        {
            var session = await repository.GetTeacherSessionAsync(id, options.Subject, ct)
                ?? throw new ServiceException(404, "Сессия преподавателя не найдена");
            CheckSubject(session);

            var answer = await repository.FindAnswerAsync(id, options.Subject, day, ct);
            if (answer is null)
            {
                bool[] yesterday = await history.PreviousAsync(id, day, ct);

                var rule = new RuleSpec(session.Kind, session.A, session.B);
                var random = new TeacherRandom(session.Seed, session.RandomPosition);

                answer = new TeacherAnswer
                {
                    SessionId = id, 
                    Subject = options.Subject, 
                    Day = day, 
                    Attended = request.Attended,
                    Asked = random.NextDouble() < TeacherRule.AskProbability(rule, yesterday)
                };
                await repository.SaveAnswerAsync(session, answer, random.Position, ct);
            }

            if (answer.Attended != request.Attended)
                throw new ServiceException(409, "Решение о посещении уже сохранено");
                
            var result = new AttendanceDecisionResult(id, day, options.Subject, answer.Attended, answer.Asked);
            await publisher.PublishAsync(result, ct);
            return result;
        }
        finally { gate.Release(); }
    }

    private void CheckSubject(TeacherSession session)
    {
        if (session.Subject != options.Subject)
            throw new ServiceException(409, "База преподавателя настроена для другого предмета");
    }
}
