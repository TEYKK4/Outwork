using System.Globalization;
using Microsoft.VisualBasic.FileIO;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.Evaluation;

public static class ProfileReader
{
    public static List<TestProfile> Read(string path)
    {
        using var csv = new TextFieldParser(path) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
        csv.SetDelimiters(",");
        var header = csv.ReadFields()!;
        var profiles = new List<TestProfile>();
        while (!csv.EndOfData)
        {
            var row = header.Zip(csv.ReadFields()!).ToDictionary(x => x.First, x => x.Second);
            var equipment = (Equipment)int.Parse(row["equipment_flags"], CultureInfo.InvariantCulture);
            if (equipment.ToString() != row["equipment"])
                throw new InvalidDataException($"{row["id"]}: equipment flags do not match '{row["equipment"]}'.");

            var metrics = new BodyMetrics(
                int.Parse(row["height_cm"], CultureInfo.InvariantCulture),
                float.Parse(row["weight_kg"], CultureInfo.InvariantCulture),
                int.Parse(row["age"], CultureInfo.InvariantCulture),
                row["gender"]);
            var profile = new UserProfile(Guid.Empty, row["first_name"], row["last_name"], metrics,
                Enum.Parse<FitnessLevel>(row["level"]), Enum.Parse<FitnessGoal>(row["goal"]), equipment,
                int.Parse(row["workouts_per_week"], CultureInfo.InvariantCulture), row["health_issues"], notes: "");
            profiles.Add(new TestProfile(row["id"], profile));
        }

        return profiles;
    }
}
