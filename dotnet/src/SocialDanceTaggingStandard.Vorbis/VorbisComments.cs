using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// The fields of a Vorbis comment header in stored order. Each field keeps the spelling of its name, an empty value and
/// the bytes it was read from, and the bytes after the last field are kept, so a field that no change touched renders to
/// the bytes it was read from.
/// </summary>
internal sealed class VorbisComments
{
    private const char NameTerminator = '=';
    private const char FirstNameCharacter = ' ';
    private const char LastNameCharacter = '}';
    private const int LengthBytes = sizeof(uint);

    private readonly List<Field> _fields;
    private readonly byte[] _vendor;
    private readonly byte[] _trailer;

    private VorbisComments(byte[] vendor, List<Field> fields, byte[] trailer)
    {
        _vendor = vendor;
        _fields = fields;
        _trailer = trailer;
    }

    internal IReadOnlyList<Field> Fields => _fields.AsReadOnly();

    /// <summary>True when <paramref name="name"/> can be the name of a field: at least one character from <c>0x20</c>
    /// to <c>0x7D</c>, without <c>=</c>.</summary>
    internal static bool IsFieldName(string name) =>
        name.Length > 0 && name.All(character => character is >= FirstNameCharacter and <= LastNameCharacter and not NameTerminator);

    /// <summary>The fields of a stored comment header without its signature; null when a length runs past the end.</summary>
    internal static VorbisComments? Parse(ReadOnlySpan<byte> header)
    {
        if (!TryReadLength(header, 0, out int vendorLength))
        {
            return null;
        }

        int position = LengthBytes + vendorLength;
        if (!TryReadLength(header, position, out int count))
        {
            return null;
        }

        byte[] vendor = header.Slice(LengthBytes, vendorLength).ToArray();
        position += LengthBytes;
        var fields = new List<Field>();
        for (int index = 0; index < count; index++)
        {
            if (!TryReadLength(header, position, out int length))
            {
                return null;
            }

            fields.Add(Field.Read(header.Slice(position + LengthBytes, length).ToArray()));
            position += LengthBytes + length;
        }

        return new VorbisComments(vendor, fields, header[position..].ToArray());
    }

    /// <summary>Fields in the order given, for a header that is not stored yet or that only TagLib could read.</summary>
    internal static VorbisComments Create(string vendor, IEnumerable<(string Name, IReadOnlyList<string> Values)> fields) =>
        new(Encoding.UTF8.GetBytes(vendor),
            [.. fields.SelectMany(field => field.Values.Select(value => Field.Of(field.Name, value)))],
            []);

    /// <summary>The names of the fields in stored order, with repetitions.</summary>
    internal IEnumerable<string> Names() => _fields.Select(field => field.Name).OfType<string>();

    /// <summary>The values of every field named <paramref name="name"/>, its case ignored, in stored order.</summary>
    internal IReadOnlyList<string> Values(string name) => [.. _fields.Where(field => field.Is(name)).Select(field => field.Value)];

    /// <summary>
    /// Gives <paramref name="name"/> the values <paramref name="values"/>: the fields it has keep their place and the
    /// spelling of their name, a further value goes after its last field, a field left over is removed, and an empty
    /// list removes every field. A new name is written as given, at the end.
    /// </summary>
    internal void Set(string name, IReadOnlyList<string> values)
    {
        int[] positions = [.. Enumerable.Range(0, _fields.Count).Where(index => _fields[index].Is(name))];
        if (positions.Select(index => _fields[index].Value).SequenceEqual(values, StringComparer.Ordinal))
        {
            return;
        }

        int kept = Math.Min(positions.Length, values.Count);
        for (int index = 0; index < kept; index++)
        {
            Field field = _fields[positions[index]];
            if (!string.Equals(field.Value, values[index], StringComparison.Ordinal))
            {
                _fields[positions[index]] = Field.Of(field.Name ?? name, values[index]);
            }
        }

        string spelling = positions.Length > 0 ? _fields[positions[0]].Name ?? name : name;
        int insertAt = positions.Length > 0 ? positions[^1] + 1 : _fields.Count;
        _fields.InsertRange(insertAt, values.Skip(kept).Select(value => Field.Of(spelling, value)));
        for (int index = positions.Length - 1; index >= kept; index--)
        {
            _fields.RemoveAt(positions[index]);
        }
    }

    /// <summary>The header as a file stores it after its signature.</summary>
    internal byte[] Render()
    {
        var header = new byte[LengthBytes + _vendor.Length + LengthBytes + _fields.Sum(field => LengthBytes + field.Bytes.Length) + _trailer.Length];
        Span<byte> target = header;
        target = Write(target, _vendor);
        BinaryPrimitives.WriteUInt32LittleEndian(target, (uint)_fields.Count);
        target = target[LengthBytes..];
        foreach (Field field in _fields)
        {
            target = Write(target, field.Bytes);
        }

        _trailer.CopyTo(target);
        return header;
    }

    private static Span<byte> Write(Span<byte> target, byte[] bytes)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(target, (uint)bytes.Length);
        bytes.CopyTo(target[LengthBytes..]);
        return target[(LengthBytes + bytes.Length)..];
    }

    private static bool TryReadLength(ReadOnlySpan<byte> header, int position, out int length)
    {
        length = 0;
        if (position < 0 || header.Length - position < LengthBytes)
        {
            return false;
        }

        uint stored = BinaryPrimitives.ReadUInt32LittleEndian(header[position..]);
        if (stored > header.Length - position - LengthBytes)
        {
            return false;
        }

        length = (int)stored;
        return true;
    }

    /// <summary>One field as stored. <see cref="Name"/> is null for a field without <c>=</c>, which only its bytes
    /// keep.</summary>
    internal readonly record struct Field(string? Name, string Value, byte[] Bytes)
    {
        internal static Field Of(string name, string value) => new(name, value, Encoding.UTF8.GetBytes(name + NameTerminator + value));

        internal static Field Read(byte[] bytes)
        {
            string text = Encoding.UTF8.GetString(bytes);
            int terminator = text.IndexOf(NameTerminator, StringComparison.Ordinal);
            return terminator < 0
                ? new Field(null, text, bytes)
                : new Field(text[..terminator], text[(terminator + 1)..], bytes);
        }

        internal bool Is(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);
    }
}
