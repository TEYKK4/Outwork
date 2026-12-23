using System.Security.Cryptography;
using System.Text;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Infrastructure.AI;

namespace Outwork.Evaluation;

public static class VariantPrompt
{
    private const string SchemaBlockStart = "Return ONLY valid JSON matching this schema:";
    private const string NoSchemaBlock = "Return ONLY valid JSON.\n";

    private static readonly PromptBuilder Builder = new();

    public static string Build(UserProfile profile, FeedbackRating? feedback, Variant variant)
    {
        var prompt = Builder.Build(profile, feedback);

        // V0S is meant to contain the schema; checked so that a change in PromptBuilder cannot pass unnoticed
        var start = prompt.IndexOf(SchemaBlockStart, StringComparison.Ordinal);
        if (start < 0 || start != prompt.LastIndexOf(SchemaBlockStart, StringComparison.Ordinal))
            throw new InvalidOperationException("PromptBuilder has changed: the schema block was not found exactly once.");
        if (variant != Variant.V0)
            return prompt;

        var withoutSchema = prompt[..start] + NoSchemaBlock;
        if (withoutSchema.Contains("schema", StringComparison.OrdinalIgnoreCase)
            || withoutSchema.Contains("planName", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The V0 prompt still describes the schema.");
        return withoutSchema;
    }

    public static string Hash(string prompt)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(prompt)));
}
