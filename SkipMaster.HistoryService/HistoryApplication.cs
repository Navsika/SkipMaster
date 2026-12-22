using Microsoft.EntityFrameworkCore;
using HistoryService.Contract;

namespace HistoryService;

public static class HistoryApplication
{
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        string connection = builder.Configuration.GetConnectionString("History")
            ?? throw new InvalidOperationException("Не задано подключение History");
        
        builder.Services.AddDbContext<HistoryDbContext>(options => options.UseNpgsql(connection));

        builder.Services.AddScoped<HistoryRepository>();
        builder.Services.AddScoped<SessionRepository>();
        builder.Services.AddScoped<HistorySessions>();
        builder.Services.AddHostedService<HistoryQueueConsumer>();
        //регистрация фонового сервиса singleton

        var app = builder.Build();

        app.Use(async (context, next) =>
        // добавляет middleware, стоит до эндпоинтов - значит оборачивает их все
        {
            try { await next(context); }
            catch (ServiceException error)
            {
                context.Response.StatusCode = error.StatusCode;
                await context.Response.WriteAsJsonAsync(new ApiError(error.Message));
            }
            catch (DbUpdateConcurrencyException)
            {
                context.Response.StatusCode = 409;
                await context.Response.WriteAsJsonAsync(new ApiError("Сессия изменена другим запросом"));
            }
        });

        app.MapGet("/health", async (HistoryDbContext db, CancellationToken ct) => 
            await db.Database.CanConnectAsync(ct) ? Results.Ok() : Results.StatusCode(503));

        app.MapSessionEndpoints();
        app.MapHistoryEndpoints();

        return app;
    }
}
