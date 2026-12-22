namespace HistoryService;

public sealed class SessionState
{
    public Guid Id { get; set; }
    public int Seed { get; set; }
    public int CurrentDay { get; set; }
    public int TotalPleasure { get; set; }
    public bool IsExpelled { get; set; }
    public DateTime UpdatedAt { get; set; }
}
