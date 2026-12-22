namespace StudentClient;

public readonly record struct DayResult(
    int Day,
    int TotalPleasure,
    double AveragePleasure, 
    bool IsExpelled
    )
{
    public int DayNumber => Day + 1;
}