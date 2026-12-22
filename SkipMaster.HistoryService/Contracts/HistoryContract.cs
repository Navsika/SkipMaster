namespace HistoryService.Contract;
public enum Subject { 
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
    public static int Count => All.Count;
}

public sealed record AttendanceDecisionResult(Guid SessionId, int Day, Subject Subject, bool Attended, bool Asked);
public sealed record PreviousDayResult(int Day, bool[] Asked);
public sealed record ApiError(string Error);
public sealed record StudentSession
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

public sealed record DayReady(Guid SessionId, int Day);
public sealed record CompleteDayRequest(int Day);
public sealed record CreateSessionRequest(int? Seed = null);

public static class QueueNames
//очередь rabbitmq
{
    public const string HistoryResults = "history-results";
}

public sealed class ServiceException(int statusCode, string msg) : Exception(msg)
{
    public int StatusCode { get; } = statusCode;
}