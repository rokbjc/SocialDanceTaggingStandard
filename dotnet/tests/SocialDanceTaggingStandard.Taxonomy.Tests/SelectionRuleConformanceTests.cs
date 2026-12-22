using System.Text.Json;
using SocialDanceTaggingStandard.Taxonomy;
using SocialDanceTaggingStandard.Taxonomy.Selection;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using YamlDotNet.Serialization;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>
/// Runs <c>conformance/vectors/selection/groups.json</c> (spec: Selection rules) against <see cref="SongSelector"/>, so
/// the vectors, the rules and the vocabulary cannot disagree.
/// </summary>
public sealed class SelectionRuleConformanceTests
{
    private static readonly SongSelector Selector = new(SocialDanceVocabulary.LoadDefault());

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

        var result = Evaluate(dance, ReadSong(doc.RootElement.GetProperty("tags")));

        Assert.Equal(expect.GetProperty("group").GetString(), JsonNamingPolicy.SnakeCaseLower.ConvertName(result.Group.ToString()));
        Assert.Equal(expect.GetProperty("tempo").GetString(), result.Tempo?.ToString().ToLowerInvariant());
        Assert.Equal(Strings(expect, "helps"), result.Helps.Select(field => field.Value));
    }

    [Fact]
    public void EveryShapeOfRule_HasAFittingAndAnUnfittingCase()
    {
        var pinned = ReadCases()
            .Select(c => (Shape(c.GetProperty("dance").GetString()!), c.GetProperty("expect").GetProperty("group").GetString()!))
            .ToHashSet();

        var missing = BaselineSelectionRules.ByDance.Keys
            .Select(Shape)
            .Distinct()
            .SelectMany(shape => new[] { (shape, "fits"), (shape, "does_not_fit") })
            .Where(needed => !pinned.Contains(needed));

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryRule_BelongsToADanceOfTheVocabulary()
        => Assert.Equal(
            BaselineSelectionRules.ByDance.Keys.Order(StringComparer.Ordinal),
            Selector.Dances.Select(dance => dance.Id).Order(StringComparer.Ordinal));

    [Fact]
    public void ExampleRecordings_AreNotExcludedFromTheirOwnDance()
    {
        var examples = ExampleRecordings();
        var vocabulary = SocialDanceVocabulary.LoadDefault();
        Assert.NotEmpty(examples);
        Assert.All(examples, example =>
        {
            Assert.True(vocabulary.IsValid(DimensionIds.RhythmicFeel, example.Song.RhythmicFeel!));
            Assert.All(example.Song.Genres, genre => Assert.True(vocabulary.IsValid(DimensionIds.Genre, genre)));
        });

        var excluded = examples
            .Where(example => Selector.Evaluate(example.Dance, example.Song)?.Group == SelectionGroup.DoesNotFit)
            .Select(example => $"{example.Dance}: {example.Song.RhythmicFeel}, {string.Join("; ", example.Song.Genres)}");

        Assert.Empty(excluded);
    }

    private static SelectionResult Evaluate(string danceId, SongTags song)
        => Selector.Evaluate(Selector.Dances.Single(dance => dance.Id == danceId), song)!;

    /// <summary>The fields of a rule and their order, without the values; rules of one shape are evaluated alike.</summary>
    private static string Shape(string danceId)
    {
        var rule = BaselineSelectionRules.ByDance[danceId];
        var decides = string.Join(" + ", rule.Decides.Select(fields => string.Join(" else ", fields)));
        return $"{decides} | {string.Join(" + ", rule.Helps)} | {(rule.RuledOutFeels.Count > 0 ? "rules out" : "")}";
    }

    private static List<(VocabularyTerm Dance, SongTags Song)> ExampleRecordings()
    {
        var vocabulary = SocialDanceVocabulary.LoadDefault();
        var dances = vocabulary.Dances([.. vocabulary.Packs.Keys]);
        using var reader = File.OpenText(ConformancePaths.Resolve("data/example-tracks.yaml"));
        var examples = new DeserializerBuilder().IgnoreUnmatchedProperties().Build().Deserialize<ExampleFile>(reader);
        return [.. examples.Typical.SelectMany(entry => entry.Tracks.Select(track => (
            dances.Resolve(entry.Dance)!, new SongTags { RhythmicFeel = track.RhythmicFeel, Genres = [track.Genre] })))];
    }

    private static List<JsonElement> ReadCases()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(ConformancePaths.Resolve("conformance/vectors/selection/groups.json")));
        return [.. doc.RootElement.GetProperty("cases").EnumerateArray().Select(c => c.Clone())];
    }

    private static SongTags ReadSong(JsonElement tags) => new()
    {
        Dances = Strings(tags, "dance"),
        Genres = Strings(tags, "genre"),
        RhythmicFeel = tags.TryGetProperty("rhythmic_feel", out var feel) ? feel.GetString() : null,
        Bpm = tags.TryGetProperty("bpm", out var bpm) ? bpm.GetInt32() : null,
        BpmConfirmed = Strings(tags, "confirmed_gates").Contains("bpm"),
    };

    private static string[] Strings(JsonElement owner, string property)
        => owner.TryGetProperty(property, out var values) ? [.. values.EnumerateArray().Select(v => v.GetString()!)] : [];

    private sealed class ExampleFile
    {
        [YamlMember(Alias = "typical")]
        public List<ExampleDance> Typical { get; init; } = [];
    }

    private sealed class ExampleDance
    {
        [YamlMember(Alias = "dance")]
        public string Dance { get; init; } = "";

        [YamlMember(Alias = "tracks")]
        public List<ExampleTrack> Tracks { get; init; } = [];
    }

    private sealed class ExampleTrack
    {
        [YamlMember(Alias = "rhythmic_feel")]
        public string RhythmicFeel { get; init; } = "";

        [YamlMember(Alias = "genre")]
        public string Genre { get; init; } = "";
    }
}
