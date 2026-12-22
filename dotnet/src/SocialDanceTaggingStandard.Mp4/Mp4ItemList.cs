using System.Collections.Immutable;
using SocialDanceTaggingStandard.Containers;
using TagLib;
using TagLib.Mpeg4;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>
/// Reads and writes single atoms of the iTunes item list. A write leaves exactly one atom with one <c>data</c>
/// atom under the given name; every other atom stays as it was read.
/// </summary>
internal sealed class Mp4ItemList(AppleItemListBox list)
{
    private const uint ImplicitFlag = (uint)AppleDataBox.FlagType.ContainsData;
    private const uint TextFlag = (uint)AppleDataBox.FlagType.ContainsText;
    private const uint IntegerFlag = (uint)AppleDataBox.FlagType.ForTempo;
    private const int IndexOffset = 2;

    /// <summary>The non-empty text of every <c>data</c> atom, in file order.</summary>
    internal IReadOnlyList<string> ReadText(Mp4AtomType type) => TextOf(Find(type));

    /// <inheritdoc cref="ReadText(Mp4AtomType)" />
    internal IReadOnlyList<string> ReadText(Mp4FreeformName name) => TextOf(Find(name, StringComparison.Ordinal));

    /// <summary>The text of every freeform atom whose name equals <paramref name="name"/> in any case, in file
    /// order.</summary>
    internal IReadOnlyList<string> ReadTextIgnoringCase(Mp4FreeformName name) => TextOf(Find(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The name of every freeform atom under <see cref="Mp4FreeformName.Mean"/>, in file order, with
    /// repeats.</summary>
    internal IEnumerable<Mp4FreeformName> FreeformNames() =>
        list.Children
            .Where(IsITunesFreeform)
            .Select(item => LabelOf(item, BoxNames.Name))
            .OfType<string>()
            .Select(name => new Mp4FreeformName(name));

    /// <summary>The text of every text <c>data</c> atom of the freeform atoms named exactly <paramref name="name"/>, or
    /// when there is none, named <paramref name="name"/> in another case; in file order with empty texts kept. Atoms
    /// whose every text is empty read as no values; null when there is no such atom.</summary>
    internal IReadOnlyList<string>? ReadValues(Mp4FreeformName name)
    {
        List<Box> items = Find(name, StringComparison.Ordinal) is { Count: > 0 } exact ? exact : Find(name, StringComparison.OrdinalIgnoreCase);
        if (items.Count == 0)
        {
            return null;
        }

        string[] texts = [.. DataOf(items).Where(data => data.Flags == TextFlag).Select(data => data.Data.Count == 0 ? string.Empty : data.Text)];
        return texts.All(text => text.Length == 0) ? [] : texts;
    }

    /// <summary>Replaces the freeform atoms named <paramref name="name"/> in any case with one atom named exactly
    /// <paramref name="name"/> that holds one <c>data</c> atom per value: null removes them, an empty list leaves one
    /// empty <c>data</c> atom.</summary>
    internal void WriteValues(Mp4FreeformName name, IReadOnlyList<string>? values) =>
        Replace(Find(name, StringComparison.OrdinalIgnoreCase), BoxNames.Freeform, values is null
            ? []
            :
            [
                Label(BoxNames.Mean, Mp4FreeformName.Mean),
                Label(BoxNames.Name, name.Value),
                .. values.Count == 0 ? [TextData(string.Empty)] : values.Select(TextData),
            ]);

    /// <summary>Every atom of the list in file order: the text of each text <c>data</c> atom, empty texts kept, and the
    /// body of an atom that holds any other <c>data</c> atom.</summary>
    internal ImmutableArray<RawTagEntry> RawEntries(Mp4AtomType commentAtom) =>
        [.. list.Children.Select(item => RawEntry(item, commentAtom))];

    internal uint? ReadInteger(Mp4AtomType type) =>
        DataOf(Find(type))
            .Where(data => data.Flags is ImplicitFlag or IntegerFlag && data.Data.Count is > 0 and <= sizeof(uint))
            .Select(data => (uint?)data.Data.ToUInt())
            .FirstOrDefault();

    /// <summary>The number of a <c>trkn</c> or <c>disk</c> atom, the 16 bits after two reserved bytes and before the
    /// total; null when there is none or it is 0.</summary>
    internal int? ReadIndex(Mp4AtomType type) =>
        DataOf(Find(type))
            .Where(data => data.Flags == ImplicitFlag && data.Data.Count >= IndexOffset + sizeof(ushort))
            .Select(data => (int)data.Data.Mid(IndexOffset, sizeof(ushort)).ToUShort())
            .FirstOrDefault() is > 0 and var index
            ? index
            : null;

    internal void WriteText(Mp4AtomType type, string? value) =>
        Replace(Find(type), BytesOf(type), string.IsNullOrEmpty(value) ? [] : [TextData(value)]);

    internal void WriteText(Mp4FreeformName name, string? value) => WriteFreeform(name, value, StringComparison.Ordinal);

    /// <summary>Replaces every freeform atom whose name equals <paramref name="name"/> in any case with one atom named
    /// exactly <paramref name="name"/>.</summary>
    internal void WriteTextIgnoringCase(Mp4FreeformName name, string? value) =>
        WriteFreeform(name, value, StringComparison.OrdinalIgnoreCase);

    internal void WriteInteger(Mp4AtomType type, ushort? value) =>
        Replace(Find(type), BytesOf(type), value is { } number
            ? [new AppleDataBox(ByteVector.FromUShort(number), IntegerFlag)]
            : []);

    internal void Remove(Mp4AtomType type) => Replace(Find(type), BytesOf(type), []);

    private List<Box> Find(Mp4AtomType type)
    {
        ByteVector bytes = BytesOf(type);
        return [.. list.Children.Where(item => item.BoxType.Equals(bytes))];
    }

    private List<Box> Find(Mp4FreeformName name, StringComparison nameComparison) =>
        [.. list.Children.Where(item => IsITunesFreeform(item)
            && string.Equals(LabelOf(item, BoxNames.Name), name.Value, nameComparison))];

    private static bool IsITunesFreeform(Box item) =>
        item.BoxType.Equals(BoxNames.Freeform)
        && string.Equals(LabelOf(item, BoxNames.Mean), Mp4FreeformName.Mean, StringComparison.Ordinal);

    private void WriteFreeform(Mp4FreeformName name, string? value, StringComparison nameComparison) =>
        Replace(Find(name, nameComparison), BoxNames.Freeform, string.IsNullOrEmpty(value)
            ? []
            : [Label(BoxNames.Mean, Mp4FreeformName.Mean), Label(BoxNames.Name, name.Value), TextData(value)]);

    private void Replace(List<Box> existing, ByteVector type, IReadOnlyList<Box> content)
    {
        foreach (Box surplus in existing.Skip(content.Count == 0 ? 0 : 1))
        {
            list.RemoveChild(surplus);
        }

        if (content.Count == 0)
        {
            return;
        }

        Box? item = existing.FirstOrDefault();
        if (item is null)
        {
            item = new AppleAnnotationBox(type);
            list.AddChild(item);
        }

        item.ClearChildren();
        foreach (Box child in content)
        {
            item.AddChild(child);
        }
    }

    private static RawTagEntry RawEntry(Box item, Mp4AtomType commentAtom)
    {
        AppleDataBox[] data = [.. (item.Children ?? []).OfType<AppleDataBox>()];
        ImmutableArray<string> texts = [.. data.Where(box => box.Flags == TextFlag).Select(box => box.Text ?? string.Empty)];
        ReadOnlyMemory<byte>? binary = data.Any(box => box.Flags != TextFlag) ? BodyOf(item) : null;
        (SourceKey key, TagRegion region) = KeyOf(item, commentAtom);
        return new RawTagEntry(key, texts, binary, region);
    }

    private static (SourceKey Key, TagRegion Region) KeyOf(Box item, Mp4AtomType commentAtom)
    {
        string type = item.BoxType.ToString(StringType.Latin1);
        if (!item.BoxType.Equals(BoxNames.Freeform))
        {
            return (SourceKey.Mp4Atom(type), string.Equals(type, commentAtom.Value, StringComparison.Ordinal) ? TagRegion.Comments : TagRegion.None);
        }

        if (LabelOf(item, BoxNames.Mean) is not { } mean || string.IsNullOrWhiteSpace(mean)
            || LabelOf(item, BoxNames.Name) is not { } name || string.IsNullOrWhiteSpace(name))
        {
            return (SourceKey.Mp4Atom(type), TagRegion.None);
        }

        return (SourceKey.Mp4Freeform(mean, name), IsITunesFreeform(item) ? TagRegion.UserText : TagRegion.None);
    }

    private static ReadOnlyMemory<byte>? BodyOf(Box item) =>
        (byte[])[.. (item.Children ?? []).SelectMany(child => child.Render().Data)];

    private static IReadOnlyList<string> TextOf(List<Box> items) =>
        [.. DataOf(items).Where(data => data.Flags == TextFlag && data.Data.Count > 0).Select(data => data.Text)];

    private static IEnumerable<AppleDataBox> DataOf(List<Box> items) =>
        items.SelectMany(item => item.Children ?? []).OfType<AppleDataBox>();

    private static string? LabelOf(Box item, ByteVector type) =>
        (item.GetChild(type) as AppleAdditionalInfoBox)?.Data.ToString(StringType.UTF8).TrimStart('\0');

    private static AppleAdditionalInfoBox Label(ByteVector type, string text) =>
        new(type, 0, 0) { Data = ByteVector.FromString(text, StringType.UTF8) };

    private static AppleDataBox TextData(string value) => new(ByteVector.FromString(value, StringType.UTF8), TextFlag);

    private static ByteVector BytesOf(Mp4AtomType type) => ByteVector.FromString(type.Value, StringType.Latin1);
}
