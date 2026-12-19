using System.Globalization;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using TagLib;
using TagLib.Id3v2;
using Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// Portable ID3v2 tag accessors for the SDTS standard-frame surface, as extension members on the TagLib#
/// <c>Tag</c>: the multi-value text frames, the credits and the canonical user comment (the empty-description COMM slot).
/// <see cref="Id3Tag"/> offers the same members without a TagLib# type.
/// MediaMonkey-specific columns (<c>COMM:Songs-DB_*</c>) live in <c>SocialDanceTaggingStandard.MediaMonkey</c>
/// (the generated mirror map), this layer carries no MM5 knowledge.
/// </summary>
public static class Id3TaxonomyExtensions
{
    private const string CanonicalCommentSeparator = "; ";
    private const int LanguageCodeLength = 3;

    extension(Tag tag)
    {
        /// <summary>
        /// Reads the canonical user-comment COMM frame (description = "" or null: TagLib treats both as the
        /// "no description" canonical slot). Use this instead of <see cref="TagLib.Tag.Comment"/> when the file
        /// might carry custom COMM frames, because TagLib's default getter falls back to "first available COMM
        /// frame" and can surface a custom frame's text. Different texts of several canonical frames (one per
        /// language) are joined with <c>"; "</c>, so that writing the comment back loses none of them. Returns empty
        /// string when no canonical frame exists.
        /// </summary>
        public string GetCanonicalComment() =>
            string.Join(CanonicalCommentSeparator, tag.GetFrames<CommentsFrame>(Id3Frames.COMM.Value)
                .Where(frame => string.IsNullOrEmpty(frame.Description) && !string.IsNullOrEmpty(frame.Text))
                .Select(frame => frame.Text)
                .Distinct(StringComparer.Ordinal));

        /// <summary>
        /// Writes the canonical user-comment COMM frame (empty description, language "XXX"). Drops any
        /// pre-existing empty-description COMM frames in other languages, so a single canonical frame
        /// remains (TagLib's <c>Get</c> matches by (description, language) and would otherwise add a twin that
        /// readers pick non-deterministically). An existing "XXX" frame is kept in place. Empty
        /// <paramref name="value"/> creates an empty canonical frame so a deliberate clear persists.
        /// </summary>
        public void SetCanonicalComment(string value)
        {
            string text = value ?? "";
            CommentsFrame[] canonical = [.. tag.GetFrames<CommentsFrame>(Id3Frames.COMM.Value).Where(f => string.IsNullOrEmpty(f.Description))];
            CommentsFrame? kept = canonical.FirstOrDefault(f => string.Equals(f.Language, Id3Language.Unspecified.Value, StringComparison.Ordinal));
            foreach (CommentsFrame stale in canonical.Where(f => !ReferenceEquals(f, kept)))
            {
                tag.RemoveFrame(stale);
            }

            if (kept is null)
            {
                kept = new CommentsFrame(Id3CommentDescription.Canonical.Value, Id3Language.Unspecified.Value, StringType.UTF8);
                tag.AddFrame(kept);
            }

            kept.TextEncoding = Id3TextEncodings.For(kept.TextEncoding, text);
            kept.Text = text;
        }

        /// <summary>
        /// Adds a note to the canonical user comment without rewriting what is there: the SDTS convention for
        /// any tool that writes into the user's comment. An empty comment becomes the note; otherwise the note is
        /// appended after <c>"; "</c>. The existing text is kept verbatim (never reordered, trimmed or
        /// de-duplicated): it is the user's prose and may itself contain <c>"; "</c>. A blank note, or one already
        /// present as a whole <c>"; "</c>-separated entry, changes nothing, so a writer that runs twice does not
        /// stack the same note. Writes through <see cref="SetCanonicalComment"/>.
        /// </summary>
        public void AppendCanonicalComment(string note)
        {
            ArgumentNullException.ThrowIfNull(note);
            var entry = note.Trim();
            if (entry.Length == 0)
            {
                return;
            }

            var existing = tag.GetCanonicalComment();
            if (existing.Split(CanonicalCommentSeparator).Contains(entry, StringComparer.Ordinal))
            {
                return;
            }

            tag.SetCanonicalComment(existing.Length == 0 ? entry : existing + CanonicalCommentSeparator + entry);
        }

        /// <summary>The genre values (TCON). A numeric ID3v1 code reads as the name of that genre.</summary>
        public IEnumerable<string> GetGenres() => MultiValueText.Split(tag.Genres);

        /// <summary>Writes <paramref name="genres"/> to TCON as plain text, one text value each, without duplicates.
        /// No genres removes the frame.</summary>
        public void SetGenres(params IEnumerable<string> genres)
        {
            ArgumentNullException.ThrowIfNull(genres);

            // The Genres setter of TagLib writes ID3v1 codes, which MediaMonkey shows as numbers.
            WriteValues(tag, Id3Frames.TCON, genres.Distinct(StringComparer.Ordinal));
        }

        /// <summary>The mood values (TMOO).</summary>
        public IEnumerable<string> GetMoods() => ReadValues(tag, Id3Frames.TMOO);

        /// <summary>Writes <paramref name="moods"/> to TMOO, one text value each. No moods removes the frame.</summary>
        public void SetMoods(params IEnumerable<string> moods)
        {
            ArgumentNullException.ThrowIfNull(moods);
            WriteValues(tag, Id3Frames.TMOO, moods);
        }

        /// <summary>The performing artists (TPE1).</summary>
        public IReadOnlyList<string> GetArtists() => ReadValues(tag, Id3Frames.TPE1);

        /// <summary>Writes the performing artists to TPE1, one text value each. No values removes the frame.</summary>
        public void SetArtists(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            WriteValues(tag, Id3Frames.TPE1, values);
        }

        /// <summary>The album artists (TPE2).</summary>
        public IReadOnlyList<string> GetAlbumArtists() => ReadValues(tag, Id3Frames.TPE2);

        /// <summary>Writes the album artists to TPE2, one text value each. No values removes the frame.</summary>
        public void SetAlbumArtists(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            WriteValues(tag, Id3Frames.TPE2, values);
        }

        /// <summary>The composers (TCOM).</summary>
        public IReadOnlyList<string> GetComposers() => ReadValues(tag, Id3Frames.TCOM);

        /// <summary>Writes the composers to TCOM, one text value each. No values removes the frame.</summary>
        public void SetComposers(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            WriteValues(tag, Id3Frames.TCOM, values);
        }

        /// <summary>The authors of the words (TEXT).</summary>
        public IReadOnlyList<string> GetLyricists() => ReadValues(tag, Id3Frames.TEXT);

        /// <summary>Writes the authors of the words to TEXT, one text value each. No values removes the frame.</summary>
        public void SetLyricists(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            WriteValues(tag, Id3Frames.TEXT, values);
        }

        /// <summary>The languages of the words (TLAN). The ID3v2.3 form <c>engfra</c> reads as two codes.</summary>
        public IReadOnlyList<string> GetLyricLanguages() => [.. ReadValues(tag, Id3Frames.TLAN).SelectMany(LanguageCodes)];

        /// <summary>Writes the languages of the words to TLAN, one text value each. No values removes the frame.</summary>
        public void SetLyricLanguages(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            WriteValues(tag, Id3Frames.TLAN, values);
        }

        /// <summary>The record labels (TPUB).</summary>
        public IReadOnlyList<string> GetLabels() => ReadValues(tag, Id3Frames.TPUB);

        /// <summary>Writes the record labels to TPUB, joined in one text value. No values removes the frame.</summary>
        public void SetLabels(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            WriteJoinedValue(tag, Id3Frames.TPUB, values);
        }

        /// <summary>BPM from the standard TBPM frame; null when unset (0). Bypasses no numeric-genre quirk:
        /// TBPM is a plain integer frame.</summary>
        public int? GetBpm()
            => tag.BeatsPerMinute == 0 ? null : (int)tag.BeatsPerMinute;

        /// <summary>Writes BPM to TBPM (0/negative/null clears it).</summary>
        public void SetBpm(int? value)
            => Id3TextFrames.SetSingle(tag, Id3Frames.TBPM, value is > 0 ? value.Value.ToString(CultureInfo.InvariantCulture) : null);

        /// <summary>The raw 0–255 POPM byte for owner <paramref name="owner"/> (default <c>no@email</c>);
        /// null when no such POPM frame exists.</summary>
        public int? GetRating(PopmOwner? owner = null)
        {
            var frame = PopularimeterFrame.Get(tag, (owner ?? PopmOwner.Default).Value, create: false);
            return frame?.Rating;
        }

        /// <summary>Writes the raw 0–255 POPM byte for <paramref name="owner"/>; null removes the frame.</summary>
        public void SetRating(int? value, PopmOwner? owner = null)
        {
            var user = (owner ?? PopmOwner.Default).Value;
            if (value is null)
            {
                var existing = PopularimeterFrame.Get(tag, user, create: false);
                if (existing is not null) tag.RemoveFrame(existing);
                return;
            }

            var frame = PopularimeterFrame.Get(tag, user, create: true);
            frame.Rating = (byte)Math.Clamp(value.Value, 0, 255);
        }

        /// <summary>Involved people (TIPL) as (role, name) pairs. Another spelling of a role that SDTS names
        /// (<c>Mixer</c>) reads as that role (<c>mix</c>); any other role reads as it is stored.</summary>
        public IReadOnlyList<InvolvedPerson> GetInvolvedPeople()
            => [.. ReadPairs(tag, Id3Frames.TIPL).Select(p => new InvolvedPerson(CreditRoles.Normalize(p.Key), p.Value))];

        /// <summary>Writes involved people to TIPL as an alternating (role, name) string list, with the same role
        /// spelling as <see cref="GetInvolvedPeople"/> returns.</summary>
        public void SetInvolvedPeople(IReadOnlyList<InvolvedPerson> people)
        {
            ArgumentNullException.ThrowIfNull(people);
            WritePairs(tag, Id3Frames.TIPL, people.Select(p => (CreditRoles.Normalize(p.Role), p.Name)));
        }

        /// <summary>Musician credits (TMCL): raw (instrument, name) pairs.</summary>
        public IReadOnlyList<MusicianCredit> GetMusicianCredits()
            => [.. ReadPairs(tag, Id3Frames.TMCL).Select(p => new MusicianCredit(p.Key, p.Value))];

        /// <summary>Writes musician credits to TMCL as an alternating (instrument, name) string list.</summary>
        public void SetMusicianCredits(IReadOnlyList<MusicianCredit> credits)
        {
            ArgumentNullException.ThrowIfNull(credits);
            WritePairs(tag, Id3Frames.TMCL, credits.Select(c => (c.Instrument, c.Name)));
        }
    }

    // Only lower case is split, because some tools store a name such as "French" there.
    private static IEnumerable<string> LanguageCodes(string value) =>
        value.Length % LanguageCodeLength == 0 && value.All(char.IsAsciiLetterLower)
            ? value.Chunk(LanguageCodeLength).Select(code => new string(code))
            : [value];

    internal static IReadOnlyList<string> ReadValues(Tag tag, Id3FrameId frameId) =>
        MultiValueText.Split(TextInformationFrame.Get(tag, frameId.Value, StringType.UTF8, create: false)?.Text ?? []);

    internal static void WriteValues(Tag tag, Id3FrameId frameId, IEnumerable<string> values)
    {
        string[] text = [.. values.Where(value => !string.IsNullOrEmpty(value))];
        if (text.Length == 0)
        {
            tag.RemoveFrames(frameId.Value);
            return;
        }

        WriteText(tag, frameId, text);
    }

    private static void WriteText(Tag tag, Id3FrameId frameId, string[] text)
    {
        TextInformationFrame frame = TextInformationFrame.Get(tag, frameId.Value, StringType.UTF8, create: true);
        frame.TextEncoding = Id3TextEncodings.For(frame.TextEncoding, text);
        frame.Text = text;
    }

    private static void WriteJoinedValue(Tag tag, Id3FrameId frameId, IEnumerable<string> values) =>
        WriteValues(tag, frameId, MultiValueText.JoinOrNull([.. values]) is { } joined ? [joined] : []);

    // Alternating "paired text" frames (ID3v2.4 §4.2.2): [label0, name0, label1, name1, ...].
    // TagLib 2.3.0 has no typed TIPL/TMCL class: they are generic TextInformationFrame by 4-char id.
    private static IReadOnlyList<KeyValuePair<string, string>> ReadPairs(Tag tag, Id3FrameId frameId)
    {
        var frame = TextInformationFrame.Get(tag, frameId.Value, StringType.UTF8, false);
        string[] text = frame?.Text ?? [];
        var pairs = new List<KeyValuePair<string, string>>(text.Length / 2);
        for (int i = 0; i + 1 < text.Length; i += 2)
        {
            pairs.Add(new(text[i], text[i + 1]));
        }

        return pairs;
    }

    private static void WritePairs(Tag tag, Id3FrameId frameId, IEnumerable<(string Label, string Name)> pairs)
    {
        var flat = new List<string>();
        foreach (var (label, name) in pairs)
        {
            flat.Add(label);
            flat.Add(name);
        }

        if (flat.Count == 0)
        {
            tag.RemoveFrames(frameId.Value);
            return;
        }

        WriteText(tag, frameId, [.. flat]);
    }
}
