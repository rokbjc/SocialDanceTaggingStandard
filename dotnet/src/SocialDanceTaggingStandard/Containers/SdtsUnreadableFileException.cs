namespace SocialDanceTaggingStandard.Containers;

/// <summary>A file whose bytes are not the format its container reads: a wrong signature, a structure that ends early,
/// or a tag that cannot be parsed. Retrying does not help, unlike an <see cref="IOException"/>, which this is not. The
/// opening containers throw it in place of TagLib's <c>CorruptFileException</c> and <c>UnsupportedFormatException</c> and
/// of an <see cref="EndOfStreamException"/>, which stay its <see cref="Exception.InnerException"/>.</summary>
public sealed class SdtsUnreadableFileException : Exception
{
    /// <summary>A damaged <paramref name="file"/>, with what is wrong in <paramref name="message"/>.</summary>
    public SdtsUnreadableFileException(FileInfo file, string message)
        : base(message)
    {
        ArgumentNullException.ThrowIfNull(file);
        File = file;
    }

    /// <summary>A damaged <paramref name="file"/>, which <paramref name="innerException"/> of the parser reported.</summary>
    public SdtsUnreadableFileException(FileInfo file, string message, Exception innerException)
        : base(message, innerException)
    {
        ArgumentNullException.ThrowIfNull(file);
        File = file;
    }

    /// <summary>The file that could not be read.</summary>
    public FileInfo File { get; }
}
