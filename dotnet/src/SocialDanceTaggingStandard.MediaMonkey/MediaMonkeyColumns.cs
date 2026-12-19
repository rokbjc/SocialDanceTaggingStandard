using System.Collections.Frozen;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.MediaMonkey;

/// <summary>
/// MediaMonkey 5's columns on every container, keyed by the <see cref="MmNamedColumns"/> ids whatever the format: an
/// MP3, WAV or AIFF file keeps them in <c>COMM:Songs-DB_*</c> frames and <c>TXXX:Quality</c>, an MP4 file in
/// <c>----:com.apple.iTunes</c> items and Vorbis comments in fields of the column's name.
/// </summary>
public static class MediaMonkeyColumns
{
    private static readonly FrozenSet<TagKey> Columns = MmNamedColumns.All.ToFrozenSet();

    /// <summary>
    /// The columns of <paramref name="container"/> as one keyed source over its regions; the source reads and writes the
    /// container in memory, and <see cref="ISdtsContainer.Save"/> stores the changes. A key that is not one of
    /// <see cref="MmNamedColumns.All"/> throws <see cref="ArgumentException"/>. Writing a column the format has no
    /// place for throws <see cref="SdtsFieldNotSupportedException"/> with <see cref="RefusalReason.NoHome"/> and
    /// changes nothing; <see cref="KeyOf"/> returns null for such a column. Writing <see cref="MmNamedColumns.Occasion"/>
    /// into an ID3 tag also writes the legacy <see cref="MediaMonkeyFrames.MusicMatchSituation"/> comment. In the ID3 tag
    /// of an <see cref="ISdtsId3Tagged"/> container a <c>COMM</c> column reads the first frame of its description with
    /// text, whatever its language, and a write leaves exactly one frame of the description, in the language
    /// <c>XXX</c>; other ID3 containers use <see cref="ISdtsContainer.Comments"/>.
    /// </summary>
    public static ISdtsKeyedSource Open(ISdtsContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (!Enum.IsDefined(container.Format))
        {
            throw new ArgumentException($"The container has no defined tag format: {container.Format}.", nameof(container));
        }

        return new ColumnSource(container);
    }

    /// <summary>Where a container of <paramref name="format"/> stores <paramref name="column"/>, or null when the format
    /// has no place for it.</summary>
    public static SourceKey? KeyOf(TagKey column, TagFormat format)
    {
        CheckColumn(column);
        return format switch
        {
            TagFormat.Id3v2 => MmNamedColumns.Id3CommentDescriptions.TryGetValue(column, out TagKey description)
                ? SourceKey.ForComment(description, format)
                : SourceKey.ForUserText(Id3UserTextDescription(column), format),
            TagFormat.Mp4 => MmNamedColumns.NotInMp4.ContainsKey(column) ? null : SourceKey.ForUserText(column, format),
            TagFormat.VorbisComment => MmNamedColumns.NotInVorbisComments.ContainsKey(column) ? null : SourceKey.ForUserText(column, format),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a defined tag format."),
        };
    }

    private static void CheckColumn(TagKey column)
    {
        if (!Columns.Contains(column))
        {
            throw new ArgumentException($"'{column.Value}' is not a MediaMonkey column of {nameof(MmNamedColumns)}.", nameof(column));
        }
    }

    private static TagKey Id3UserTextDescription(TagKey column) =>
        MmNamedColumns.Id3UserTextDescriptions.TryGetValue(column, out TagKey description)
            ? description
            : throw new InvalidOperationException($"The column '{column.Value}' has no ID3 frame in {nameof(MmNamedColumns)}.");

    private static string NoHomeReason(TagKey column, TagFormat format) => format switch
    {
        TagFormat.Mp4 => MmNamedColumns.NotInMp4.GetValueOrDefault(column, ""),
        TagFormat.VorbisComment => MmNamedColumns.NotInVorbisComments.GetValueOrDefault(column, ""),
        _ => "",
    };

    private sealed class ColumnSource(ISdtsContainer container) : ISdtsKeyedSource
    {
        private static readonly TagKey MusicMatchSituation = new(MediaMonkeyFrames.MusicMatchSituation);

        public IReadOnlyList<TagKey> Keys =>
            [.. MmNamedColumns.All.Where(Contains).OrderBy(FirstPosition)];

        public string? Get(TagKey key)
        {
            CheckColumn(key);
            return Home(key) is { } home ? home.Region.Get(home.Key) : null;
        }

        public void Set(TagKey key, string? value)
        {
            CheckColumn(key);
            if (Home(key) is not { } home)
            {
                if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                string reason = NoHomeReason(key, container.Format);
                throw new SdtsFieldNotSupportedException(
                    container.Format,
                    key.Value,
                    RefusalReason.NoHome,
                    $"A {container.Format} container has no place for the MediaMonkey column '{key.Value}'; nothing was changed. {reason}".TrimEnd());
            }

            home.Region.Set(home.Key, value);
            if (container.Format == TagFormat.Id3v2 && key == MmNamedColumns.Occasion)
            {
                Id3Comments.Set(MusicMatchSituation, value);
            }
        }

        public bool Contains(TagKey key) => Get(key) is not null;

        private ISdtsSource Id3Comments =>
            container is ISdtsId3Tagged { Id3Tag: { } tag } ? new Id3ColumnComments(tag) : container.Comments;

        private (ISdtsSource Region, TagKey Key)? Home(TagKey column) => container.Format switch
        {
            TagFormat.Id3v2 => MmNamedColumns.Id3CommentDescriptions.TryGetValue(column, out TagKey description)
                ? (Id3Comments, description)
                : (container.UserText, Id3UserTextDescription(column)),
            TagFormat.Mp4 => MmNamedColumns.NotInMp4.ContainsKey(column) ? null : (container.UserText, column),
            TagFormat.VorbisComment => MmNamedColumns.NotInVorbisComments.ContainsKey(column) ? null : (container.UserText, column),
            _ => throw new InvalidOperationException($"The container has no defined tag format: {container.Format}."),
        };

        private int FirstPosition(TagKey column)
        {
            int position = container.Format == TagFormat.Id3v2 ? RawPosition(column) : UserTextPosition(column);
            return position < 0 ? int.MaxValue : position;
        }

        private int RawPosition(TagKey column)
        {
            SourceKey source = KeyOf(column, container.Format)
                ?? throw new InvalidOperationException($"The column '{column.Value}' has no ID3 frame.");
            IReadOnlyList<RawTagEntry> entries = container.RawEntries;
            for (int index = 0; index < entries.Count; index++)
            {
                if (entries[index].Key.Matches(source))
                {
                    return index;
                }
            }

            return -1;
        }

        private int UserTextPosition(TagKey column)
        {
            IReadOnlyList<TagKey> keys = container.UserText.Keys;
            int exact = IndexOf(keys, column, StringComparison.Ordinal);
            return exact >= 0 ? exact : IndexOf(keys, column, StringComparison.OrdinalIgnoreCase);
        }

        private static int IndexOf(IReadOnlyList<TagKey> keys, TagKey column, StringComparison comparison)
        {
            for (int index = 0; index < keys.Count; index++)
            {
                if (string.Equals(keys[index].Value, column.Value, comparison))
                {
                    return index;
                }
            }

            return -1;
        }
    }

    /// <summary>The <c>COMM</c> frames of one description as MediaMonkey columns: the first frame with text in any language
    /// is the value; a write keeps one frame, the first in <c>XXX</c> or else the first of the description, with its
    /// language set to <c>XXX</c>, and removes the others.</summary>
    private sealed class Id3ColumnComments(Id3Tag tag) : ISdtsSource
    {
        public string? Get(TagKey key) =>
            Frames(key).FirstOrDefault(frame => frame.Text.Length > 0)?.Text;

        public void Set(TagKey key, string? value)
        {
            Id3CommentFrame[] frames = Frames(key);
            Id3CommentFrame? kept = string.IsNullOrEmpty(value)
                ? null
                : frames.FirstOrDefault(frame => frame.Language == Id3Language.Unspecified) ?? frames.FirstOrDefault();
            foreach (Id3CommentFrame frame in frames.Where(frame => !ReferenceEquals(frame, kept)))
            {
                tag.Remove(frame);
            }

            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (kept is null)
            {
                tag.AddComment(new Id3CommentDescription(key.Value), Id3Language.Unspecified, value);
                return;
            }

            tag.SetCommentLanguage(kept, Id3Language.Unspecified);
            tag.SetCommentText(kept, value);
        }

        private Id3CommentFrame[] Frames(TagKey key) =>
            [.. tag.CommentFrames.Where(frame => string.Equals(frame.Description.Value, key.Value, StringComparison.Ordinal))];
    }
}
