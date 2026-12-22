using System.ComponentModel;
using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using StudentClient;
using StudentClient.Contract;

try
{
    string command = args.Length > 0 ? args[0] : "new";

    if (command is not ("new" or "continue"))
        throw new ArgumentException("Использование: new или continue");

    int days = 100;
    int delayMs = 5000;
    int seed = Random.Shared.Next();
    Guid? sessionId = null;

    for (int i = 1; i < args.Length; i += 2)
    {
        if (i + 1 >= args.Length)
            throw new ArgumentException("У параметра отсутствует значение");
        switch (args[i])
        {
            case "--seed": seed = int.Parse(args[i+1]); break;
            case "--session": sessionId = Guid.Parse(args[i+1]); break;
            default:
                throw new ArgumentException($"Неизвестный параметр {args[i]}");
        }
    }

    if (command == "new" && sessionId is not null)
        throw new ArgumentException("--session используется только с continue");
    if (command == "continue" && args.Contains("--seed"))
        throw new ArgumentException("--seed используется только с new");

    var builder = Host.CreateApplicationBuilder();
    builder.Services.AddHttpClient();
    using var host = builder.Build();

    var httpClientFactory = host.Services.GetRequiredService<IHttpClientFactory>();
    var config = host.Services.GetRequiredService<IConfiguration>();

    string historyUrl = config["History:Url"]
        ?? throw new InvalidOperationException("Не задан History:Url");
    
    Uri[] teachersUrls = config.GetSection("TeacherUrls")
        .Get<string[]>()?
        .Select(url => new Uri(url.TrimEnd('/') + "/"))
        .ToArray()
        ?? throw new InvalidOperationException("Не заданы TeachersUrls");

    using var historyHttp = httpClientFactory.CreateClient();
    historyHttp.BaseAddress = new Uri(historyUrl.TrimEnd('/') + "/");
    historyHttp.Timeout = TimeSpan.FromSeconds(30);

    var history = new HistoryClient(historyHttp);

    StudentSession session;
    if (command == "new")
        session = await history.CreateAsync(seed, CancellationToken.None);
    else session = await history.LoadAsync(sessionId, CancellationToken.None) ?? throw new InvalidOperationException("Сесиия не найдена");

    Console.WriteLine($"Сессия: {session.Id};" + $"сохраненно дней: {session.CurrentDay}; " + $"seed: {session.Seed}");

    //настройка остановки
    using var cancellation = new CancellationTokenSource();
    ConsoleCancelEventHandler handler = (_, e) =>
    {
        e.Cancel = true;
        cancellation.Cancel();
    };
    Console.CancelKeyPress += handler;
    Task keyboard = WatchKeyboardAsync(cancellation);
    try
    {
        var rabbitFactory = new ConnectionFactory
        {
            HostName = config["RabbitMq:Host"] ?? "localhost",
            UserName = config["RabbitMq:User"] ?? "skipmaster",
            Password = config["RabbitMq:Password"] ?? "skipmaster",
            AutomaticRecoveryEnabled = false
        };
        await using var rabbit = await rabbitFactory.CreateConnectionAsync(cancellation.Token);
        using var simulation = new StudentSimulation(teachersUrls, history, session, httpClientFactory, rabbit);

        await simulation.StartAsync(cancellation.Token);
        Console.WriteLine("Симуляция запущена");

        for (int i = 0; i < days && !simulation.IsFinished; i++)
        {
            await Task.Delay(delayMs, cancellation.Token);
            var result = await simulation.RunDayAsync(cancellation.Token);
            Console.WriteLine($"День: {result.DayNumber} " +
                $"общее удовольствие {result.TotalPleasure}; " + 
                $"среднее {result.AveragePleasure:F2}");

            if (result.IsExpelled)
            {
                Console.WriteLine("Студент отчислен");
                break;
            }
        }

        if (simulation.IsFinished) Console.WriteLine("Сессия заверешена");
    }
    catch (OperationCanceledException)
        when (cancellation.IsCancellationRequested) {Console.WriteLine("Симуляция остановлена");}
    finally
    {
        cancellation.Cancel();
        await keyboard;
        Console.CancelKeyPress -= handler;
    }
}
catch (Exception error) when (
    error is HttpRequestException
        or IOException
        or ArgumentException
        or InvalidOperationException
        or FormatException
        or OverflowException
        or OperationCanceledException
        or BrokerUnreachableException
)
{
    Console.Error.WriteLine($"Выполнение остановлено: {error.Message}");
    Environment.ExitCode = 1;
}

static async Task WatchKeyboardAsync(CancellationTokenSource cancellation)
    {
        if (Console.IsInputRedirected)
            return;
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                if (Console.KeyAvailable)
                {
                    Console.ReadKey(intercept: true);
                    cancellation.Cancel();
                    return;
                }
                await Task.Delay(100, cancellation.Token);
            }
        }
        catch (OperationCanceledException)
            when (cancellation.IsCancellationRequested){}
        catch (InvalidOperationException){}
        catch (IOException){}
}
