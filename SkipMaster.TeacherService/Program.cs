using TeacherService;
using Microsoft.EntityFrameworkCore;

var app = TeacherApplication.Build(args);
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<TeacherDbContext>().Database.EnsureCreatedAsync();
await app.RunAsync();
