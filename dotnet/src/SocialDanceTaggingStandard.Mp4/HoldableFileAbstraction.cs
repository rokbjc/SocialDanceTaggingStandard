namespace SocialDanceTaggingStandard.Mp4;

/// <summary>Opens the file for TagLib with the sharing TagLib's own abstraction uses, except while <see cref="Hold"/>
/// runs: then TagLib reads and writes through one exclusive stream, so no other handle can change the file between
/// TagLib's save and the writes that follow it.</summary>
internal sealed class HoldableFileAbstraction(FileInfo file) : TagLib.File.IFileAbstraction
{
    // Null while nothing holds the file.
    private FileStream? _held;

    public string Name => file.FullName;

    public Stream ReadStream => _held ?? new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read);

    public Stream WriteStream => _held ?? new FileStream(file.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

    public void CloseStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!ReferenceEquals(stream, _held))
        {
            stream.Dispose();
        }
    }

    /// <summary>Opens the file for reading and writing without sharing and runs <paramref name="action"/> with that
    /// stream, which TagLib also uses until <paramref name="action"/> returns.</summary>
    internal void Hold(Action<FileStream> action)
    {
        if (_held is not null)
        {
            throw new InvalidOperationException($"'{file.FullName}' is already held.");
        }

        using FileStream held = new(file.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        _held = held;
        try
        {
            action(held);
        }
        finally
        {
            _held = null;
        }
    }
}
