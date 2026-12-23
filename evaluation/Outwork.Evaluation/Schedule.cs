using Outwork.API.Domain.Enums;

namespace Outwork.Evaluation;

// 108 profiles x 3 variants, then 12 profiles x 3 feedback conditions x 3 repetitions for M9.
// Profiles go in random order, and the variants (conditions) of each profile go in random order too,
// so the load on the provider and the time of day do not coincide with a variant.
public static class Schedule
{
    public const int Seed = 20261226;
    private const int M9Repetitions = 3;

    public static List<PlannedRequest> Build(IReadOnlyList<TestProfile> mainProfiles, IReadOnlyList<TestProfile> m9Profiles)
    {
        var random = new Random(Seed);
        var requests = new List<PlannedRequest>();

        foreach (var profile in Shuffled(mainProfiles, random))
            foreach (var variant in Shuffled(Enum.GetValues<Variant>(), random))
                Add("main", profile, variant, feedback: null, repetition: 1);

        FeedbackRating?[] conditions = [FeedbackRating.TooEasy, null, FeedbackRating.TooHard];
        for (var repetition = 1; repetition <= M9Repetitions; repetition++)
            foreach (var profile in Shuffled(m9Profiles, random))
                foreach (var feedback in Shuffled(conditions, random))
                    Add("m9", profile, Variant.V1, feedback, repetition);

        return requests;

        void Add(string part, TestProfile profile, Variant variant, FeedbackRating? feedback, int repetition)
        {
            var prompt = VariantPrompt.Build(profile.Profile, feedback, variant);
            requests.Add(new PlannedRequest(requests.Count + 1, part, profile, variant, feedback, repetition,
                prompt, VariantPrompt.Hash(prompt)));
        }
    }

    private static T[] Shuffled<T>(IReadOnlyList<T> items, Random random)
    {
        var copy = items.ToArray();
        random.Shuffle(copy);
        return copy;
    }
}
