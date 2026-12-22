
using StudentClient.Contract;

namespace SkipMaster.StudentClient;

public static class StudentStrategy
{
    private const double RiskThreshold = 0.0002;
    private static readonly Hypothesis[] Hypotheses = CreateHypotheses();

    public static bool[] DecideDay(int day, IReadOnlyList<StudentDay> history)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentOutOfRangeException.ThrowIfNegative(day);

        var weights = InitializeWeights();
        var yesterday = CreateEmptyDay();

        // пересчитываем веса гипотез на основании всей истории
        for (int d = 0; d < day; d++)
        {
            var record = history[d];
            var today = CreateEmptyDay();
            foreach (var subject in Subjects.All)
            {
                today[subject] = record.Attended[(int)subject] && record.Asked[(int)subject];
                UpdateWeights( weights[subject], today[subject], yesterday);
            }
            yesterday = today;
        }

        return MakeDecision(weights, yesterday);
    }

    private static Dictionary<Subject, Dictionary<Hypothesis, double>> InitializeWeights()
    {
        var weights = new Dictionary<Subject, Dictionary<Hypothesis, double>>();
        foreach (var subject in Subjects.All)
        {
            var subjectWeights = new Dictionary<Hypothesis, double>();
            foreach (var hypothesis in Hypotheses)
            {
                double weight = hypothesis switch
                {
                    { A: null } => 1.0 / 3,
                    { B: null } => 1.0 / 3 / Subjects.Count,
                    _ => 1.0 / 3 / (Subjects.Count * (Subjects.Count - 1) / 2)
                };
                subjectWeights.Add(hypothesis, weight);
            }
            weights.Add(subject, subjectWeights);
        }

        return weights;
    }

    private static void UpdateWeights(
        Dictionary<Hypothesis, double> weights,
        bool wasAsked,
        IReadOnlyDictionary<Subject, bool> yesterday)
    {
        double total = 0;

        foreach (var hypothesis in Hypotheses)
        {
            double probability = hypothesis.Predict(yesterday);

            double likelihood = wasAsked
                ? probability
                : 1 - probability;

            weights[hypothesis] *= likelihood;
            total += weights[hypothesis];
        }

        if (total == 0)
            return;

        foreach (var hypothesis in Hypotheses)
            weights[hypothesis] /= total;
    }

    private static bool[] MakeDecision( Dictionary<Subject, Dictionary<Hypothesis, double>> weights, IReadOnlyDictionary<Subject, bool> yesterday)
    {
        var plan = new bool[Subjects.Count];
        foreach (var subject in Subjects.All)
        {
            double probability = 0;
            foreach (var hypothesis in Hypotheses)
                probability += weights[subject][hypothesis] * hypothesis.Predict(yesterday);
            plan[(int)subject] = probability >= RiskThreshold;
        }
        return plan;
    }

    private static Dictionary<Subject, bool> CreateEmptyDay()
    {
        return Subjects.All.ToDictionary(subject => subject, _ => false);
    }

    private static Hypothesis[] CreateHypotheses()
    {
        var hypotheses = new List<Hypothesis>{new(null, null)};

        foreach (var subject in Subjects.All)
            hypotheses.Add(new Hypothesis(subject, null));

        for (int i = 0; i < Subjects.Count; i++)
            for (int j = i + 1; j < Subjects.Count; j++)
                hypotheses.Add(new Hypothesis(Subjects.All[i], Subjects.All[j]));

        return hypotheses.ToArray();
    }

    private readonly record struct Hypothesis(Subject? A, Subject? B)
    {
        public double Predict(IReadOnlyDictionary<Subject, bool> yesterday)
        {
            if (A is null)
                return 0.5;
            bool result = B is null ? yesterday[A.Value]: yesterday[A.Value] ^ yesterday[B.Value];
            return result ? 1.0 : 0.0;
        }
    }
}
