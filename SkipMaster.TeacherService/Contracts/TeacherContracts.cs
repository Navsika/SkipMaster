namespace TeacherService.Contracts;

public enum Subject { 
    Calculus,
    LinearAlgebra, 
    DiscreteMath, 
    Programming, 
    Physics, 
    English }

public static class Subjects
{
    public static IReadOnlyList<Subject> All { get; } = Enum.GetValues<Subject>();
    public static int Count => All.Count;
}

public sealed record AttendanceDecisionRequest(bool Attended);
public sealed record AttendanceDecisionResult(Guid SessionId, int Day, Subject Subject, bool Attended, bool Asked);
public sealed record TeacherInfo(Subject Subject);

public sealed record PreviousDayResult(int Day, bool[] Asked);
public sealed record ApiError(string Error);

public static class QueueNames
{
    public const string HistoryResults = "history-results";
}
public sealed class ServiceException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}