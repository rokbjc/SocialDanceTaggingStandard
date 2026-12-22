using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>Finds the one media data box of a plain MP4 file by walking its top-level boxes.</summary>
internal static class Mp4AudioLayout
{
    private const int MaxBoxesWalked = 4096;

    private static readonly uint[] FragmentBoxes = [Mp4Box.MovieFragment, Mp4Box.MovieFragmentRandomAccess, Mp4Box.SegmentIndex];

    /// <summary>The whole <c>mdat</c> box, header included; null unless the file has exactly one, is not fragmented,
    /// every box fits the file and TagLib places its invariant range on the same box.</summary>
    internal static SdtsAudioRange? Find(FileInfo file, FileStream stream)
    {
        SdtsAudioRange? mediaData = null;
        int mediaDataCount = 0;
        long position = 0;
        for (int walked = 0; position < stream.Length; walked++)
        {
            if (walked == MaxBoxesWalked || Mp4Box.Read(stream, position, stream.Length) is not { } box)
            {
                return null;
            }

            if (box.Type == Mp4Box.MediaData)
            {
                mediaDataCount++;
                mediaData = new SdtsAudioRange(position, box.End);
            }
            else if (FragmentBoxes.Contains(box.Type) || (box.Type == Mp4Box.Movie && !IsUnfragmentedMovie(stream, box)))
            {
                return null;
            }

            position = box.End;
        }

        return mediaDataCount == 1 && mediaData is { } only && TagLibAgrees(file, stream, only) ? only : null;
    }

    private static bool IsUnfragmentedMovie(FileStream stream, Mp4Box movie)
    {
        long position = movie.PayloadStart;
        for (int walked = 0; position < movie.End; walked++)
        {
            if (walked == MaxBoxesWalked || Mp4Box.Read(stream, position, movie.End) is not { } child
                || child.Type == Mp4Box.MovieExtends)
            {
                return false;
            }

            position = child.End;
        }

        return true;
    }

    private static bool TagLibAgrees(FileInfo file, FileStream stream, SdtsAudioRange mediaData)
    {
        try
        {
            using var onDisk = new TagLib.Mpeg4.File(new HeldFileAbstraction(file, stream), TagLib.ReadStyle.None);
            return onDisk.InvariantStartPosition == mediaData.Start && onDisk.InvariantEndPosition == mediaData.End;
        }
        catch (TagLib.CorruptFileException)
        {
            // A movie box that TagLib cannot parse leaves the audio unknown, which the null result reports.
            return false;
        }
    }
}
