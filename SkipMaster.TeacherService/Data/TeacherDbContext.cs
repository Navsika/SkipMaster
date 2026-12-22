using Microsoft.EntityFrameworkCore;
using TeacherService.Contracts;

namespace TeacherService;

public sealed class TeacherSession
{
    public Guid SessionId { get; set; }
    public Subject Subject { get; set; }
    public int Seed { get; set; }
    public long RandomPosition { get; set; }
    public RuleKind Kind { get; set; }
    public Subject? A { get; set; }
    public Subject? B { get; set; }
}

public sealed class TeacherAnswer
{
    public Guid SessionId { get; set; }
    public Subject Subject { get; set; }
    public int Day { get; set; }
    public bool Attended { get; set; }
    public bool Asked { get; set; }
}

public sealed class TeacherDbContext(DbContextOptions<TeacherDbContext> options) : DbContext(options)
{
    public DbSet<TeacherSession> Sessions => Set<TeacherSession>();
    public DbSet<TeacherAnswer> Answers => Set<TeacherAnswer>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TeacherSession>().HasKey(e => new { e.SessionId, e.Subject });
        modelBuilder.Entity<TeacherAnswer>().HasKey(e => new { e.SessionId, e.Subject, e.Day });
        modelBuilder.Entity<TeacherAnswer>()
            .HasOne<TeacherSession>()
            .WithMany()
            .HasForeignKey(e => new { e.SessionId, e.Subject });
    }
}