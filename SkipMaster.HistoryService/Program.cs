using HistoryService;

var app = HistoryApplication.Build(args);
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<HistoryDbContext>().Database.EnsureCreatedAsync();
}
await app.RunAsync();
