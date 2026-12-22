using Microsoft.EntityFrameworkCore;
using TeacherService.Contracts;

namespace TeacherService;

public static class TeacherApplication
{
    public static WebApplication Build(string[] args, IResultPublisher? publisher = null)
    {
        var builder = WebApplication.CreateBuilder(args);

        if (!Enum.TryParse<Subject>(builder.Configuration["Teacher:Subject"], true, out var subject) || !Enum.IsDefined(subject))
            throw new InvalidOperationException("Укажите один из шести предметов");

        string connection = builder.Configuration.GetConnectionString("Teacher")
            ?? throw new InvalidOperationException("Не задано подключение Teacher");

        string historyUrl = builder.Configuration["History:Url"] ?? "http://localhost:5100/";
        builder.Services.AddDbContext<TeacherDbContext>(options => options.UseNpgsql(connection));
        builder.Services.AddSingleton(new TeacherOptions(subject, builder.Configuration.GetValue<int?>("Teacher:Seed")));
        
        builder.Services.AddHttpClient<HistoryClient>(client =>
            {
                client.BaseAddress = new Uri(historyUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(15);
            }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) });

        builder.Services.AddSingleton<IResultPublisher>(publisher ?? new TeacherRabbitPublicsher(
            builder.Configuration["RabbitMq:Host"] ?? "localhost",
            builder.Configuration["RabbitMq:User"] ?? "skipmaster",
            builder.Configuration["RabbitMq:Password"] ?? "skipmaster_dev"));

        builder.Services.AddScoped<TeacherRepository>();
        builder.Services.AddScoped<TeacherEngine>();
        builder.Services.AddSingleton<TeacherSessionLocks>();
        var app = builder.Build();

        app.Use(async (context, next) =>
        {
            try { await next(context); }
            catch (ServiceException error)
            {
                context.Response.StatusCode = error.StatusCode;
                await context.Response.WriteAsJsonAsync(new ApiError(error.Message));
            }
            catch (HttpRequestException)
            {
                context.Response.StatusCode = 503;
                await context.Response.WriteAsJsonAsync(new ApiError("История недоступна"));
            }
            catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
            {
                context.Response.StatusCode = 504;
                await context.Response.WriteAsJsonAsync(new ApiError("Истекло время ожидания истории"));
            }
            catch (DbUpdateConcurrencyException)
            {
                context.Response.StatusCode = 409;
                await context.Response.WriteAsJsonAsync(new ApiError("Сессия одновременно изменена другим запросом"));
            }
        });

        app.MapGet("/health", async (TeacherDbContext db, CancellationToken ct) =>
            await db.Database.CanConnectAsync(ct) ? Results.Ok(new TeacherInfo(subject)) : Results.StatusCode(503));
        app.MapTeacherEndpoints();
        return app;
    }
}
