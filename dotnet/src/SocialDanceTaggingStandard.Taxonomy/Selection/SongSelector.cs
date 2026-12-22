using System.Collections.Frozen;
using System.Globalization;

namespace SocialDanceTaggingStandard.Taxonomy.Selection;

/// <summary>
/// Tells which songs to offer for a dance, by the selection rules of the standard (spec: Selection rules). It reads tags
/// only and never writes one. Immutable, so one instance serves every thread.
/// </summary>
public sealed class SongSelector
{
    private readonly Dimension _dances;
    private readonly Dimension _feels;
    private readonly Dimension _genres;
    private readonly FrozenDictionary<string, string> _topGenreById;
    private readonly FrozenDictionary<string, DanceProfile> _profileByDance;

    /// <summary>
    /// Creates a selector over <paramref name="vocabulary"/>. A customized vocabulary counts: the aliases and genres a
    /// deployment adds resolve here too.
    /// </summary>
    /// <exception cref="ArgumentException">The vocabulary has no genres or no rhythmic feels.</exception>
    public SongSelector(SocialDanceVocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);
        _dances = vocabulary.Dances([.. vocabulary.Packs.Keys]);
        _feels = Required(DimensionIds.RhythmicFeel);
        _genres = Required(DimensionIds.Genre);
        _topGenreById = TopAncestors(_genres);
        Dances = [.. _dances.Terms.Where(dance => BaselineSelectionRules.ByDance.ContainsKey(dance.Id))];
        _profileByDance = Dances.ToFrozenDictionary(dance => dance.Id, Profile, StringComparer.Ordinal);

        Dimension Required(DimensionId id) => vocabulary.Dimension(id)
            ?? throw new ArgumentException($"The vocabulary has no dimension '{id.Value}'.", nameof(vocabulary));
    }

    private enum Answer
    {
        No,
        Unknown,
        Yes,
    }

    /// <summary>The dances that have a selection rule, in catalog order.</summary>
    public IReadOnlyList<VocabularyTerm> Dances { get; }

    /// <summary>The group of <paramref name="song"/> for <paramref name="dance"/>, or null when the dance has no rule.</summary>
    /// <param name="dance">A term of a dance dimension, for example from <see cref="Dances"/>. A genre may have the same id
    /// (<c>salsa</c>) and is not told apart.</param>
    /// <param name="song">The tags of the song.</param>
    public SelectionResult? Evaluate(VocabularyTerm dance, SongTags song)
    {
        ArgumentNullException.ThrowIfNull(dance);
        ArgumentNullException.ThrowIfNull(song);
        if (!_profileByDance.TryGetValue(dance.Id, out DanceProfile? profile)) return null;

        SelectionRule rule = profile.Rule;
        string? feel = song.RhythmicFeel is { } value ? _feels.Resolve(value)?.Id : null;
        Answer genreAnswer = AskGenre(profile, song);

        return new SelectionResult(
            Group(),
            rule.Reads(FieldIds.Bpm) ? profile.BandOf(song.Bpm) : null,
            [.. rule.Helps.Where(field => Ask(field) == Answer.Yes)]);

        SelectionGroup Group()
        {
            if (Ids(_dances, song.Dances).Contains(dance.Id)) return SelectionGroup.Tagged;

            Answer[] decisions = [.. rule.Decides.Select(Decide)];
            if (decisions.Contains(Answer.No) || (feel is not null && rule.RuledOutFeels.Contains(feel)))
            {
                return SelectionGroup.DoesNotFit;
            }

            bool musicSaysYes = SaysYes(FieldIds.RhythmicFeel) || SaysYes(FieldIds.Genre);
            if (musicSaysYes && decisions.All(answer => answer == Answer.Yes)) return SelectionGroup.Fits;

            bool genreIsRelated = rule.Reads(FieldIds.Genre) && GenreIsRelated(profile, song);
            return musicSaysYes || genreIsRelated ? SelectionGroup.Check : SelectionGroup.TooFewTags;
        }

        bool SaysYes(FieldId field) => rule.Reads(field) && Ask(field) == Answer.Yes;

        Answer Decide(IReadOnlyList<FieldId> fields)
            => fields.Select(Ask).FirstOrDefault(answer => answer != Answer.Unknown, Answer.Unknown);

        Answer Ask(FieldId field)
        {
            if (field == FieldIds.Bpm) return AskTempo(profile, song);
            if (field == FieldIds.RhythmicFeel) return AskFeel(rule, feel);
            if (field == FieldIds.Genre) return genreAnswer;
            throw new InvalidOperationException($"The selection rule of '{dance.Id}' names the field '{field.Value}', which has no answer.");
        }
    }

    private static Answer AskTempo(DanceProfile dance, SongTags song)
    {
        if (song.Bpm is not { } bpm) return Answer.Unknown;
        if (dance.BandOf(bpm) is not null) return Answer.Yes;
        bool mayBeHalfOrDouble = Holds(dance.Tempo, bpm * 2d) || Holds(dance.Tempo, bpm / 2d);
        return mayBeHalfOrDouble && !song.BpmConfirmed ? Answer.Unknown : Answer.No;
    }

    private static Answer AskFeel(SelectionRule rule, string? feel)
    {
        if (feel is null) return Answer.Unknown;
        return rule.CoreFeels.Contains(feel) ? Answer.Yes : Answer.No;
    }

    private Answer AskGenre(DanceProfile dance, SongTags song)
    {
        HashSet<string> genres = Ids(_genres, song.Genres);
        if (genres.Count == 0) return Answer.Unknown;
        if (genres.Overlaps(dance.TypicalGenres)) return Answer.Yes;
        return GenreIsRelated(dance, song) ? Answer.Unknown : Answer.No;
    }

    private bool GenreIsRelated(DanceProfile dance, SongTags song)
        => Ids(_genres, song.Genres).Any(genre => dance.TopGenres.Contains(_topGenreById[genre]));

    private DanceProfile Profile(VocabularyTerm dance)
    {
        var typicalGenres = dance.Attributes.GetValueOrDefault("typical_genres") is IEnumerable<object?> names
            ? Ids(_genres, names.OfType<string>())
            : [];
        return new DanceProfile(
            BaselineSelectionRules.ByDance[dance.Id],
            Band(dance, "tempo"),
            Band(dance, "tempo_wide"),
            typicalGenres.ToFrozenSet(StringComparer.OrdinalIgnoreCase),
            typicalGenres.Select(genre => _topGenreById[genre]).ToFrozenSet(StringComparer.OrdinalIgnoreCase));
    }

    private static FrozenDictionary<string, string> TopAncestors(Dimension genres)
    {
        var parentById = genres.Terms.ToDictionary(
            genre => genre.Id, genre => genre.Attributes.GetValueOrDefault("parent") as string, StringComparer.OrdinalIgnoreCase);
        return parentById.Keys.ToFrozenDictionary(id => id, TopAncestor, StringComparer.OrdinalIgnoreCase);

        // An overlay may add a genre whose parents form a loop.
        string TopAncestor(string id)
        {
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { id };
            while (parentById[id] is { } parent && parentById.ContainsKey(parent) && visited.Add(parent))
            {
                id = parent;
            }
            return id;
        }
    }

    private static HashSet<string> Ids(Dimension dimension, IEnumerable<string> values)
        => values.Select(dimension.Resolve).OfType<VocabularyTerm>().Select(term => term.Id).ToHashSet(StringComparer.Ordinal);

    private static BpmRange? Band(VocabularyTerm dance, string name)
    {
        return Bound("min") is { } min && Bound("max") is { } max ? new BpmRange(min, max) : null;

        int? Bound(string end) => dance.Attributes.GetValueOrDefault($"{name}_{end}") is string bpm
            ? int.Parse(bpm, CultureInfo.InvariantCulture)
            : null;
    }

    private static bool Holds(BpmRange? band, double bpm) => band is { } range && bpm >= range.Min && bpm <= range.Max;

    private sealed record DanceProfile(
        SelectionRule Rule,
        BpmRange? Tempo,
        BpmRange? TempoWide,
        FrozenSet<string> TypicalGenres,
        FrozenSet<string> TopGenres)
    {
        public TempoBand? BandOf(int? bpm) => bpm switch
        {
            { } value when Holds(Tempo, value) => TempoBand.Comfort,
            { } value when Holds(TempoWide, value) => TempoBand.Wide,
            _ => null,
        };
    }
}
