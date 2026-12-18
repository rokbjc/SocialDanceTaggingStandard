using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>Every Vorbis comment field, keyed by name. A repeated field reads as one joined value.</summary>
internal sealed class VorbisFieldSource(VorbisCommentFile file) : ISdtsKeyedSource
{
    private const char FirstNameCharacter = ' ';
    private const char LastNameCharacter = '}';
    private const char NameTerminator = '=';

    public IReadOnlyList<TagKey> Keys =>
        [.. file.FieldNamesInFileOrder().Select(name => new TagKey(name.Value)).Where(key => Get(key) is not null)];

    public string? Get(TagKey key) => MultiValueText.JoinOrNull(file.ReadField(new VorbisFieldName(key.Value)));

    public void Set(TagKey key, string? value)
    {
        if (!IsFieldName(key.Value))
        {
            throw new ArgumentException($"'{key.Value}' is not a valid Vorbis comment field name.", nameof(key));
        }

        file.WriteField(new VorbisFieldName(key.Value), string.IsNullOrEmpty(value) ? [] : [value]);
    }

    private static bool IsFieldName(string name) =>
        name.Length > 0 && name.All(character => character is >= FirstNameCharacter and <= LastNameCharacter and not NameTerminator);
}
