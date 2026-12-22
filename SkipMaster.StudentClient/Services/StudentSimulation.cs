using RabbitMQ.Client;
using SkipMaster.StudentClient;
using StudentClient.Contract;

namespace StudentClient;

public sealed class StudentSimulation : IDisposable
{
    public const int SessionDays = 100;
    private readonly HttpClient[] _httpClients;
    private readonly TeacherClient[] _teachers;
    private readonly HistoryClient _history;
    private readonly IConnection _dayReady;
    private StudentSession _session;
    private bool _started;

    public Guid SessionId => _session.Id;
    public int CurrentDay => _session.CurrentDay;
    public int TotalPleasure => _session.TotalPleasure;
    public bool IsFinished => _session.IsExpelled || CurrentDay >= SessionDays;

    public StudentSimulation(IReadOnlyList<Uri> urls, HistoryClient history, StudentSession session,
        IHttpClientFactory httpClientFactory, IConnection dayReady)
    {
        if (urls.Count != Subjects.Count)
            throw new ArgumentException ("Указаны не все адреса преподавателей");
        _history = history;
        _dayReady = dayReady;
        _session = session;

        _httpClients = urls.Select(url =>
        {
            var client = httpClientFactory.CreateClient();
            client.BaseAddress = url;
            return client;
        }).ToArray();

        _teachers = _httpClients.Select(client => new TeacherClient(client)).ToArray();
    }

    public async Task StartAsync(CancellationToken ct)
    {
        if (_started)
            throw new InvalidOperationException("Сессия уже началась");

        if (IsFinished)
            throw new InvalidOperationException("Сессия уже завершилась");

        foreach (var teacher in _teachers)
            await teacher.RegisterSessionAsync(SessionId, ct);
        _started = true;
    }

    public async Task<DayResult> RunDayAsync(CancellationToken ct)
    {
        if (!_started || IsFinished)
            throw new InvalidOperationException("Сессия не запущена или уже завершена");

        var history = await _history.GetHistoryAsync(SessionId, ct);
        bool[] plan = StudentStrategy.DecideDay(CurrentDay, history);

        for (int i = 0; i < Subjects.Count; i++)
            await _teachers[i].AttendanceAsync(SessionId, CurrentDay, plan[i], ct);

        await using var channel = await _dayReady.CreateChannelAsync(cancellationToken: ct);
        var ready = await DayReadyQueue.WaitAsync(channel, SessionId, CurrentDay, ct);
        _session = await _history.CompleteDayAsync(SessionId, ready.Day, ct);
        await channel.BasicAckAsync(ready.DeliveryTag, false, ct);
        
        var dayResult = new DayResult(ready.Day, 
            _session.TotalPleasure, (double)_session.TotalPleasure / _session.CurrentDay, _session.IsExpelled);
        return dayResult;
    }
    
    public void Dispose()
    {
        foreach (var client in _httpClients)
            client.Dispose();
    }
}
