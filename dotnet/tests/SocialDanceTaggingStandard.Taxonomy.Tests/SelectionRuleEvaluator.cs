using System.Globalization;
using SocialDanceTaggingStandard.Taxonomy;
using YamlDotNet.Serialization;

namespace SocialDanceTaggingStandard.Tests;

internal sealed record TaggedSong(
    IReadOnlyList<string> Dances, int? Bpm, string? Feel, IReadOnlyList<string> Genres, bool BpmConfirmed);

internal sealed record SelectionResult(string Group, string? Tempo, IReadOnlyList<string> Helps);

/// <summary>
/// The selection rules of the spec, written once more to prove the conformance vectors. It lives with the tests
/// because the packages offer no API for the rules yet.
/// </summary>
internal sealed class SelectionRuleEvaluator
{
    private const string Bpm = "bpm";
    private const string Feel = "rhythmic_feel";
    private const string Genre = "genre";

    private readonly SocialDanceVocabulary _vocabulary;
    private readonly Dimension _dances;
    private readonly Dimension _feels;
    private readonly Dimension _genres;
    private readonly Dictionary<string, Rule> _rules;
    private readonly ILookup<string, string> _coreFeelsByDance;

    public SelectionRuleEvaluator(DirectoryInfo vocabulary)
    {
        _vocabulary = SocialDanceVocabulary.LoadFromYamlDirectory(vocabulary);
        _dances = _vocabulary.Dances([.. _vocabulary.Packs.Keys]);
        _feels = _vocabulary.Dimension(DimensionIds.RhythmicFeel)!;
        _genres = _vocabulary.Dimension(DimensionIds.Genre)!;
        _rules = Map(Read(new FileInfo(Path.Join(vocabulary.FullName, "selection_rules.yaml")))["rules"])
            .ToDictionary(rule => rule.Key, rule => ReadRule(Map(rule.Value)));
        _coreFeelsByDance = Map(Read(new FileInfo(Path.Join(vocabulary.FullName, "feel_scenes.yaml")))["feels"])
            .SelectMany(feel => List(Map(feel.Value).GetValueOrDefault("anchors")).Select(dance => (Dance: (string)dance, Feel: feel.Key)))
            .ToLookup(anchor => anchor.Dance, anchor => anchor.Feel);
    }

    private enum Answer { No, Unknown, Yes }

    public IReadOnlyCollection<string> Dances => _rules.Keys;

    /// <summary>The fields of a rule and their order, without the values; rules of one shape are evaluated alike.</summary>
    public string Shape(string danceId)
    {
        var rule = _rules[danceId];
        var decides = string.Join(" + ", rule.Decides.Select(fields => string.Join(" else ", fields)));
        return $"{decides} | {string.Join(" + ", rule.Helps)} | {(rule.RuledOutFeels.Count > 0 ? "rules out" : "")}";
    }

    public IReadOnlyList<(string DanceId, TaggedSong Song)> ExampleRecordings(FileInfo examples)
        => [.. List(Read(examples)["typical"]).Select(Map).SelectMany(entry => List(entry["tracks"]).Select(Map).Select(track => (
            _dances.Resolve((string)entry["dance"])!.Id,
            new TaggedSong([], null, (string)track["rhythmic_feel"], [(string)track["genre"]], BpmConfirmed: false))))];

    public SelectionResult Evaluate(string danceId, TaggedSong song)
    {
        var rule = _rules[danceId];
        var dance = _dances.Terms.Single(term => term.Id == danceId);
        var reads = rule.Decides.SelectMany(fields => fields).Concat(rule.Helps).ToHashSet();
        var tempo = reads.Contains(Bpm) ? TempoBand(dance, song.Bpm) : null;
        string[] helps = [.. rule.Helps.Where(field => Ask(field) == Answer.Yes)];
        return new SelectionResult(Group(), tempo, helps);

        string Group()
        {
            var decisions = rule.Decides.Select(Decide).ToList();
            var music = reads.Where(field => field is Feel or Genre).Select(Ask).DefaultIfEmpty(Answer.No).Max();
            if (Terms(_dances, song.Dances).Contains(dance)) return "tagged";
            if (decisions.Contains(Answer.No) || (FeelOf(song) is { } feel && rule.RuledOutFeels.Contains(feel))) return "does_not_fit";
            if (music == Answer.Yes && decisions.TrueForAll(answer => answer == Answer.Yes)) return "fits";
            var genreIsRelated = reads.Contains(Genre) && GenreIsRelated(dance, song);
            return music == Answer.Yes || genreIsRelated ? "check" : "too_few_tags";
        }

        Answer Decide(IReadOnlyList<string> fields)
            => fields.Select(Ask).FirstOrDefault(answer => answer != Answer.Unknown, Answer.Unknown);

        Answer Ask(string field) => field switch
        {
            Bpm => AskTempo(dance, song),
            Feel => AskFeel(dance, song),
            Genre => AskGenre(dance, song),
            _ => throw new InvalidOperationException($"selection_rules.yaml names the field '{field}', which has no answer."),
        };
    }

    private static Answer AskTempo(VocabularyTerm dance, TaggedSong song)
    {
        if (song.Bpm is not { } bpm) return Answer.Unknown;
        if (TempoBand(dance, bpm) is not null) return Answer.Yes;
        var mayBeHalfOrDouble = Holds(dance, "tempo", bpm * 2) || Holds(dance, "tempo", bpm / 2d);
        return mayBeHalfOrDouble && !song.BpmConfirmed ? Answer.Unknown : Answer.No;
    }

    private Answer AskFeel(VocabularyTerm dance, TaggedSong song)
    {
        if (FeelOf(song) is not { } feel) return Answer.Unknown;
        return _coreFeelsByDance[dance.Id].Contains(feel.Id) ? Answer.Yes : Answer.No;
    }

    private VocabularyTerm? FeelOf(TaggedSong song) => song.Feel is { } feel ? _feels.Resolve(feel) : null;

    private Answer AskGenre(VocabularyTerm dance, TaggedSong song)
    {
        var genres = Terms(_genres, song.Genres);
        if (genres.Count == 0) return Answer.Unknown;
        if (genres.Overlaps(TypicalGenres(dance))) return Answer.Yes;
        return GenreIsRelated(dance, song) ? Answer.Unknown : Answer.No;
    }

    private bool GenreIsRelated(VocabularyTerm dance, TaggedSong song)
        => Terms(_genres, song.Genres).Select(TopAncestor).Intersect(TypicalGenres(dance).Select(TopAncestor)).Any();

    private HashSet<VocabularyTerm> TypicalGenres(VocabularyTerm dance)
        => Terms(_genres, List(dance.Attributes.GetValueOrDefault("typical_genres")).Cast<string>());

    private VocabularyTerm TopAncestor(VocabularyTerm genre)
    {
        while (_genres.Terms.FirstOrDefault(term => term.Id == genre.Attributes.GetValueOrDefault("parent") as string) is { } parent)
        {
            genre = parent;
        }
        return genre;
    }

    private static string? TempoBand(VocabularyTerm dance, int? bpm) => bpm switch
    {
        { } value when Holds(dance, "tempo", value) => "comfort",
        { } value when Holds(dance, "tempo_wide", value) => "wide",
        _ => null,
    };

    private static bool Holds(VocabularyTerm dance, string band, double bpm)
        => dance.Attributes.GetValueOrDefault($"{band}_min") is string min
            && dance.Attributes.GetValueOrDefault($"{band}_max") is string max
            && bpm >= int.Parse(min, CultureInfo.InvariantCulture)
            && bpm <= int.Parse(max, CultureInfo.InvariantCulture);

    private static HashSet<VocabularyTerm> Terms(Dimension dimension, IEnumerable<string> values)
        => [.. values.Select(dimension.Resolve).OfType<VocabularyTerm>()];

    private Rule ReadRule(Dictionary<string, object> rule) => new(
        [.. List(rule["decides"]).Select(entry => entry is string field ? [field] : Names(Map(entry)["first_of"]))],
        Names(rule.GetValueOrDefault("helps")),
        Terms(_feels, Names(Map(rule.GetValueOrDefault("rules_out")).GetValueOrDefault(Feel))));

    private static Dictionary<string, object> Read(FileInfo file)
    {
        using var reader = file.OpenText();
        return Map(new DeserializerBuilder().Build().Deserialize<object>(reader));
    }

    private static Dictionary<string, object> Map(object? node)
        => node is IDictionary<object, object> map ? map.ToDictionary(pair => (string)pair.Key, pair => pair.Value) : [];

    private static IEnumerable<object> List(object? node) => node as IEnumerable<object> ?? [];

    private static string[] Names(object? node) => [.. List(node).Cast<string>()];

    private sealed record Rule(
        IReadOnlyList<IReadOnlyList<string>> Decides, IReadOnlyList<string> Helps, IReadOnlySet<VocabularyTerm> RuledOutFeels);
}
