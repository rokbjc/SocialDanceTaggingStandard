using SocialDanceTaggingStandard.Containers;
using TagLib;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>Opens a TagLib# file so that bytes TagLib cannot parse throw <see cref="SdtsUnreadableFileException"/>, while
/// an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> keeps its type for the caller to retry.</summary>
internal static class TagLibFileOpen
{
    /// <summary>Opens a file with <paramref name="create"/> and then runs <paramref name="complete"/> on it, for example
    /// a restore that reads the file again. The opened file is disposed when <paramref name="complete"/> throws.</summary>
    internal static TFile Open<TFile>(FileInfo file, Func<TFile> create, Action<TFile> complete)
        where TFile : TagLib.File
    {
        TFile opened = Parse(file, create);
        try
        {
            return Parse(file, () =>
            {
                complete(opened);
                return opened;
            });
        }
        catch
        {
            opened.Dispose();
            throw;
        }
    }

    /// <summary>Refuses the save of a file that TagLib# read as possibly corrupt, before anything is written: TagLib#
    /// refuses every save of such a file with an <see cref="InvalidOperationException"/>.</summary>
    internal static void ThrowIfPossiblyCorrupt(TagLib.File opened, FileInfo file)
    {
        if (opened.PossiblyCorrupt)
        {
            throw new SdtsUnreadableFileException(file,
                $"'{file.FullName}' may be damaged, so its tags are not saved: {string.Join("; ", opened.CorruptionReasons ?? [])}");
        }
    }

    /// <summary>Runs <paramref name="parse"/>, which reads <paramref name="file"/> through TagLib#.</summary>
    internal static T Parse<T>(FileInfo file, Func<T> parse)
    {
        try
        {
            return parse();
        }
        catch (Exception exception) when (IsParseFault(exception))
        {
            throw new SdtsUnreadableFileException(file, $"'{file.FullName}' cannot be read as audio: {exception.Message}", exception);
        }
    }

    /// <summary>Whether TagLib# threw <paramref name="exception"/> because of the bytes it parsed. It reports some data
    /// that ends early, an empty Ogg file among them, with the last four types instead of
    /// <see cref="CorruptFileException"/>; <see cref="EndOfStreamException"/> is an <see cref="IOException"/>, which a caller
    /// would otherwise retry.</summary>
    internal static bool IsParseFault(Exception exception) =>
        exception is CorruptFileException or UnsupportedFormatException
            or EndOfStreamException or ArgumentOutOfRangeException or IndexOutOfRangeException or OverflowException;
}
