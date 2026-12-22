using System.Text.Json;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>
/// Runs <c>conformance/vectors/selection/groups.json</c> (spec: Selection rules) against the rules in
/// <c>data/vocabulary/selection_rules.yaml</c>, so the vectors, the rules and the vocabulary cannot disagree.
/// </summary>
public sealed class SelectionRuleConformanceTests
{
    private static readonly SelectionRuleEvaluator Evaluator = new(new DirectoryInfo(ConformancePaths.Resolve("data/vocabulary")));

    public static TheoryData<string, string, string> Cases()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var c in ReadCases())
        {
            data.Add(c.GetProperty("dance").GetString()!, c.GetProperty("name").GetString()!, c.GetRawText());
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Group_MatchesVectors(string dance, string name, string json)
    {
        _ = name;
        using var doc = JsonDocument.Parse(json);
        var expect = doc.RootElement.GetProperty("expect");

        var result = Evaluator.Evaluate(dance, ReadSong(doc.RootElement.GetProperty("tags")));

        Assert.Equal(expect.GetProperty("group").GetString(), result.Group);
        Assert.Equal(expect.GetProperty("tempo").GetString(), result.Tempo);
        Assert.Equal(Strings(expect, "helps"), result.Helps);
    }

    [Fact]
    public void EveryShapeOfRule_HasAFittingAndAnUnfittingCase()
    {
        var pinned = ReadCases()
            .Select(c => (Evaluator.Shape(c.GetProperty("dance").GetString()!), c.GetProperty("expect").GetProperty("group").GetString()!))
            .ToHashSet();

        var missing = Evaluator.Dances
            .Select(Evaluator.Shape)
            .Distinct()
            .SelectMany(shape => new[] { (shape, "fits"), (shape, "does_not_fit") })
            .Where(needed => !pinned.Contains(needed));

        Assert.Empty(missing);
    }

    [Fact]
    public void ExampleRecordings_AreNotExcludedFromTheirOwnDance()
    {
        var excluded = Evaluator.ExampleRecordings(new FileInfo(ConformancePaths.Resolve("data/example-tracks.yaml")))
            .Where(example => Evaluator.Dances.Contains(example.DanceId))
            .Where(example => Evaluator.Evaluate(example.DanceId, example.Song).Group == "does_not_fit")
            .Select(example => $"{example.DanceId}: {example.Song.Feel}, {string.Join("; ", example.Song.Genres)}");

        Assert.Empty(excluded);
    }

    private static List<JsonElement> ReadCases()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(ConformancePaths.Resolve("conformance/vectors/selection/groups.json")));
        return [.. doc.RootElement.GetProperty("cases").EnumerateArray().Select(c => c.Clone())];
    }

    private static TaggedSong ReadSong(JsonElement tags) => new(
        Strings(tags, "dance"),
        tags.TryGetProperty("bpm", out var bpm) ? bpm.GetInt32() : null,
        tags.TryGetProperty("rhythmic_feel", out var feel) ? feel.GetString() : null,
        Strings(tags, "genre"),
        Strings(tags, "confirmed_gates").Contains("bpm"));

    private static string[] Strings(JsonElement owner, string property)
        => owner.TryGetProperty(property, out var values) ? [.. values.EnumerateArray().Select(v => v.GetString()!)] : [];
}
