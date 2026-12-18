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

    internal uint? ReadInteger(Mp4AtomType type) =>
        DataOf(Find(type))
            .Where(data => data.Flags is ImplicitFlag or IntegerFlag && data.Data.Count is > 0 and <= sizeof(uint))
            .Select(data => (uint?)data.Data.ToUInt())
            .FirstOrDefault();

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
