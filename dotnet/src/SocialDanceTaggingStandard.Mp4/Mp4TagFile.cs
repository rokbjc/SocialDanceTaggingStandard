using SocialDanceTaggingStandard.Shared;
using TagLib.Mpeg4;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>A TagLib# MP4 file that always saves the tag list it exposes.</summary>
internal sealed class Mp4TagFile : TagLib.Mpeg4.File
{
    private const int MovieLevelDepth = 2;

    private Mp4TagFile(FileInfo file, TagLib.ReadStyle style)
        : base(file.FullName, style)
    {
        IsoUserDataBox home = SelectTagHome();

        // TagLib picks one of these boxes again in Save; with several boxes and no tag list in any, it picks
        // none and drops every change without an error.
        UdtaBoxes.Clear();
        UdtaBoxes.Add(home);
        Items = new Mp4ItemList(OpenItemList(home));
        IsFragmented = !PossiblyCorrupt && HasMovieFragment();
    }

    internal Mp4ItemList Items { get; }

    internal static Mp4TagFile Open(FileInfo file, TagLib.ReadStyle style) =>
        TagLibFileOpen.Parse(file, () => new Mp4TagFile(file, style));

    /// <summary>Such a file can hold absolute audio offsets that TagLib does not move when the tags grow.</summary>
    internal bool IsFragmented { get; }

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
