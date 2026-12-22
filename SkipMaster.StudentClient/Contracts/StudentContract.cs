using System.Runtime.InteropServices.Marshalling;

namespace StudentClient.Contract;

public enum Subject
{
    Calculus,
    LinearAlgebra,
    DiscreteMath,
    Programming,
    Physics,
    English
}

public static class Subjects
{
    public static IReadOnlyList<Subject> All { get; } = Enum.GetValues<Subject>();
    public static readonly int Count = All.Count;
}

public sealed record AttendanceDecisionRequest(bool Attended);
public sealed record AttendanceDecisionResult(Guid SessionId, int Day, Subject Subject, bool Attended, bool Asked);
public sealed record TeacherInfo(Subject Subject);

public sealed record StudentSession 
// сохраняем пока Seed для восстановления всей сессии
(
    Guid Id,
    int Seed,
    int CurrentDay,
    int TotalPleasure,
    bool IsExpelled
);

public sealed record StudentDay(
    int Day,
    bool[] Attended,
    bool[] Asked
);

public sealed record SavePlanRequest(int Day, bool[] Plan);
public sealed record DayReady(Guid SessionId, int Day);
public sealed record CompleteDayRequest(int Day);
public sealed record CreateSessionRequest(int? Seed = null);


