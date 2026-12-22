using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>The id of an item of a RIFF <c>LIST INFO</c> chunk: exactly four ASCII characters, for example
/// <c>IART</c>.</summary>
public readonly record struct RiffInfoId
{
    private const int IdLength = 4;

    /// <summary>Throws <see cref="ArgumentException"/> unless <paramref name="value"/> is four ASCII characters.</summary>
    public RiffInfoId(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length != IdLength || !Ascii.IsValid(value))
        {
            throw new ArgumentException($"'{value}' is not a RIFF INFO id of four ASCII characters.", nameof(value));
        }

        Value = value;
    }

    /// <summary>The four characters.</summary>
    public string Value { get; }

    /// <summary><c>INAM</c>, the title.</summary>
    public static RiffInfoId Title { get; } = new("INAM");

    /// <summary><c>IART</c>, the artist. TagLib reads it as the album artist.</summary>
    public static RiffInfoId Artist { get; } = new("IART");

    /// <summary><c>IPRD</c>, the product, where most tools write the album.</summary>
    public static RiffInfoId Product { get; } = new("IPRD");

    /// <summary><c>DIRC</c>, the director, where TagLib writes the album.</summary>
    public static RiffInfoId Director { get; } = new("DIRC");

    /// <summary><c>ISTR</c>, the performers, where TagLib writes the artists.</summary>
    public static RiffInfoId Starring { get; } = new("ISTR");

    /// <summary><c>IWRI</c>, the writer.</summary>
    public static RiffInfoId Writer { get; } = new("IWRI");

    /// <summary><c>ICMT</c>, the comment.</summary>
    public static RiffInfoId Comment { get; } = new("ICMT");

    /// <summary><c>IGNR</c>, the genre.</summary>
    public static RiffInfoId Genre { get; } = new("IGNR");

    /// <summary><c>ICRD</c>, the creation date.</summary>
    public static RiffInfoId CreationDate { get; } = new("ICRD");

    /// <summary><c>IPRT</c>, the track number.</summary>
    public static RiffInfoId TrackPart { get; } = new("IPRT");

    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>The items of the first RIFF <c>LIST INFO</c> chunk of a file as they were on disk when it was opened: one
/// value per item in file order, decoded as UTF-8 without trailing NUL bytes, never split at <c>;</c>.</summary>
public sealed class RiffInfo
{
    private readonly FrozenDictionary<RiffInfoId, ImmutableArray<string>> _values;

    internal RiffInfo(IEnumerable<(RiffInfoId Id, string Value)> items) =>
        _values = items
            .GroupBy(item => item.Id)
            .ToFrozenDictionary(group => group.Key, group => group.Select(item => item.Value).ToImmutableArray());

    internal static RiffInfo Empty { get; } = new([]);

    /// <summary>The ids that have at least one item.</summary>
    public IReadOnlyCollection<RiffInfoId> Ids => _values.Keys;

    /// <summary>Every value of <paramref name="id"/> in file order; empty when the chunk has none.</summary>
    public IReadOnlyList<string> Values(RiffInfoId id) => _values.GetValueOrDefault(id, []);

    /// <summary>The first value of <paramref name="id"/> that is not blank; null when there is none.</summary>
    public string? First(RiffInfoId id) => Values(id).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}
