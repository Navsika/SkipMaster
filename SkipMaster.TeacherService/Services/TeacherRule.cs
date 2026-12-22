using TeacherService.Contracts;

namespace TeacherService;

public enum RuleKind { Random, Follow, Xor }

public readonly record struct RuleSpec(RuleKind Kind, Subject? A = null, Subject? B = null);

public static class TeacherRule
{
    public static RuleSpec Create(TeacherRandom random)
    {
        return random.Next(3) switch
        {
            0 => new(RuleKind.Random),
            1 => new(RuleKind.Follow, RandomSubject(random)),
            _ => CreateXor(random)
        };
    }

    private static RuleSpec CreateXor(TeacherRandom random)
    {
        Subject a = RandomSubject(random);
        Subject b;
        do { b = RandomSubject(random); } while (b == a);
        return new(RuleKind.Xor, a, b);
    }

    private static Subject RandomSubject(TeacherRandom random) => Subjects.All[random.Next(Subjects.Count)];

    public static double AskProbability(RuleSpec rule, bool[] yesterday) => rule.Kind switch
    {
        RuleKind.Random => 0.5,
        RuleKind.Follow => yesterday[(int)Require(rule.A)] ? 1.0 : 0.0,
        RuleKind.Xor => yesterday[(int)Require(rule.A)] ^ yesterday[(int)Require(rule.B)] ? 1.0 : 0.0,
        _ => throw new ArgumentOutOfRangeException(nameof(rule))
    };

    private static Subject Require(Subject? subject) => subject
        ?? throw new ArgumentException("Для правила не указан предмет.");
}
