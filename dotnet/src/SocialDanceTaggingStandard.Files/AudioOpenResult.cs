using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Files;

/// <summary>What <see cref="AudioFileFormats.Load"/> and <see cref="AudioFileFormats.LoadTagsOnly"/> found. A file that
/// is locked or denied is not a case: its <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> is
/// thrown, because retrying later can succeed.</summary>
public abstract record AudioOpenResult
{
    private AudioOpenResult()
    {
    }

    /// <summary>The file is open; the caller owns <paramref name="Container"/> and disposes it.</summary>
    public sealed record Opened(ISdtsContainer Container) : AudioOpenResult;

    /// <summary>The extension of <paramref name="File"/> has no format; the file was not read.</summary>
    public sealed record Unsupported(FileInfo File) : AudioOpenResult;

    /// <summary><paramref name="File"/> or its folder does not exist.</summary>
    public sealed record Missing(FileInfo File) : AudioOpenResult;

    /// <summary>The bytes of <paramref name="File"/> are not the format of its extension. Retrying does not help.</summary>
    public sealed record Damaged(FileInfo File, SdtsUnreadableFileException Error) : AudioOpenResult;

    /// <summary>The parse of <paramref name="File"/> did not end within <paramref name="Budget"/> and goes on in the
    /// background. <paramref name="Abandoned"/> completes when it ends, after the container it opened is disposed, with the
    /// exception it threw, or null when it opened the file. It never faults.</summary>
    public sealed record TimedOut(FileInfo File, TimeSpan Budget, Task<Exception?> Abandoned) : AudioOpenResult;
}
