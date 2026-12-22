using Microsoft.EntityFrameworkCore;
using HistoryService.Contract;

namespace HistoryService;

public sealed record HistoryEntry
{
    public Guid SessionId { get; set; }
    public int Day { get; set; }
    public Subject Subject { get; set; }
    public bool Attended { get; set; }
    public bool Asked { get; set; }

    public AttendanceDecisionResult ToResult() => new (SessionId, Day, Subject, Attended, Asked);
}

public sealed class HistoryDbContext(DbContextOptions<HistoryDbContext> options) : DbContext(options)
{
    public DbSet<HistoryEntry> Entries => Set<HistoryEntry>();
    public DbSet<SessionState> Sessions => Set<SessionState>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HistoryEntry>().HasKey(e => new { e.SessionId, e.Day, e.Subject });
        modelBuilder.Entity<SessionState>().HasKey(s => s.Id);
        modelBuilder.Entity<SessionState>().Property(s => s.CurrentDay).IsConcurrencyToken();
    }
}