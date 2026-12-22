namespace SocialDanceTaggingStandard.Shared;

/// <summary>Lets TagLib read a file through a stream the caller already holds, so TagLib parses the same bytes that
/// the caller reads afterwards.</summary>
internal sealed class HeldFileAbstraction(FileInfo file, FileStream held) : TagLib.File.IFileAbstraction
{
    public string Name => file.FullName;

    public Stream ReadStream => held;

    public Stream WriteStream => throw new NotSupportedException($"'{file.FullName}' is open for reading only.");

    // The caller owns the stream and keeps reading it after TagLib closes its view.
    public void CloseStream(Stream stream)
    {
    }
}
