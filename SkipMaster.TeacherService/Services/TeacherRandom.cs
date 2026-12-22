namespace TeacherService;

public sealed class TeacherRandom
{
    private readonly Random _random;
    public int Seed { get; }
    public long Position { get; private set; }

    public TeacherRandom(int seed, long position = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);
        Seed = seed;
        _random = new Random(seed);
        for (long i = 0; i < position; i++) _random.NextDouble();
        Position = position;
    }

    public int Next(int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        return (int)(NextDouble() * max);
    }

    public double NextDouble()
    {
        Position++;
        return _random.NextDouble();
    }
}
