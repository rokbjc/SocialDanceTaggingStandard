using SocialDanceTaggingStandard.Shared;
using TagLib;
using TagLib.Mpeg4;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>A TagLib# MP4 file that always saves the tag list it exposes.</summary>
internal sealed class Mp4TagFile : TagLib.Mpeg4.File
{
    private const int MovieLevelDepth = 2;

    private readonly FileInfo _file;
    private readonly HoldableFileAbstraction _access;
    private readonly bool _isTagHomeOutsideMovie;

    private Mp4TagFile(FileInfo file, TagLib.ReadStyle style, HoldableFileAbstraction access)
        : base(access, style)
    {
        _file = file;
        _access = access;
        IsoUserDataBox home = SelectTagHome();

        // TagLib picks one of these boxes again in Save; with several boxes and no tag list in any, it picks
        // none and drops every change without an error.
        UdtaBoxes.Clear();
        UdtaBoxes.Add(home);
        Items = new Mp4ItemList(OpenItemList(home));
        IsFragmented = !PossiblyCorrupt && HasMovieFragment();

        // A home without a parent tree is a new box, which TagLib puts into the movie box.
        _isTagHomeOutsideMovie = home.ParentTree is [var outermost, ..] && !outermost.BoxType.Equals(BoxNames.Movie);
    }

    internal Mp4ItemList Items { get; }

    internal static Mp4TagFile Open(FileInfo file, TagLib.ReadStyle style) =>
        TagLibFileOpen.Parse(file, () => new Mp4TagFile(file, style, new HoldableFileAbstraction(file)));

    /// <summary>Such a file can hold absolute audio offsets that TagLib does not move when the tags grow.</summary>
    internal bool IsFragmented { get; }

    /// <summary>True once <see cref="SaveTags"/> has begun to write. TagLib keeps the box positions from the time of
    /// reading, so a second save through this instance would damage the file; it has to be opened again.</summary>
    internal bool HasStartedWriting { get; private set; }

    /// <summary>Saves the tags through one exclusive handle; in a fragmented file it then moves the absolute fragment
    /// offsets (<see cref="Mp4FragmentOffsets"/>), whose exceptions it passes on. A fragmented file whose tag list lies
    /// in a <c>udta</c> outside the movie box throws <see cref="NotSupportedException"/> before writing, because the
    /// offsets move only with the movie box.</summary>
    internal void SaveTags(long narrowOffsetLimit) => _access.Hold(stream =>
    {
        try
        {
            TagLibFileOpen.ThrowIfPossiblyCorrupt(this, _file);
            if (IsFragmented && _isTagHomeOutsideMovie)
            {
                throw new NotSupportedException($"'{_file.FullName}' is a fragmented MP4 whose tags cannot be saved: its tag "
                    + "list lies in a user data box (udta) outside the movie box, so a save would move the fragments after "
                    + "it. Remux it first (for example ffmpeg -c copy).");
            }

            Mp4FragmentOffsets? offsets = IsFragmented ? Mp4FragmentOffsets.Read(_file, stream) : null;
            HasStartedWriting = true;
            Save();
            offsets?.Move(stream, narrowOffsetLimit, RestoreMovie);
        }
        finally
        {
            Mode = AccessMode.Closed;
        }
    });

    private void RestoreMovie(byte[] movie, Mp4Box saved)
    {
        Insert(new ByteVector(movie), saved.Start, saved.Size);
        Mode = AccessMode.Closed;
    }

    private IsoUserDataBox SelectTagHome()
    {
        // TagLib has already put an empty tag list into a lone box that has none on disk, even a track-level one.
        bool hasTagsOnDisk = TagTypesOnDisk.HasFlag(TagLib.TagTypes.Apple);
        return UdtaBoxes.Where(box => hasTagsOnDisk && HasItemList(box)).OrderBy(Depth).FirstOrDefault()
            ?? UdtaBoxes.FirstOrDefault(box => Depth(box) == MovieLevelDepth)
            ?? new IsoUserDataBox();
    }

    private static bool HasItemList(IsoUserDataBox box) => box.GetChild(BoxNames.Meta)?.GetChild(BoxNames.ItemList) is not null;

    private static int Depth(IsoUserDataBox box) => box.ParentTree?.Length ?? 0;

    private static AppleItemListBox OpenItemList(IsoUserDataBox home)
    {
        _ = new AppleTag(home); // creates the missing meta and ilst boxes
        return home.GetChild(BoxNames.Meta)?.GetChild(BoxNames.ItemList) as AppleItemListBox
            ?? throw new InvalidOperationException("TagLib created no item list in the user data box.");
    }

    private bool HasMovieFragment()
    {
        Mode = AccessMode.Read;
        try
        {
            long position = 0;
            while (position < Length)
            {
                var header = new BoxHeader(this, position);
                if (header.BoxType.Equals(BoxNames.MovieFragment))
                {
                    return true;
                }

                if (header.TotalBoxSize == 0)
                {
                    return false;
                }

                position += header.TotalBoxSize;
            }

            return false;
        }
        finally
        {
            Mode = AccessMode.Closed;
        }
    }
}
