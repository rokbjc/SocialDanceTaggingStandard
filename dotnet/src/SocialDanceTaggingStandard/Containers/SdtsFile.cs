namespace SocialDanceTaggingStandard.Containers;

/// <summary>
/// The file-backed SDTS gateway: an <see cref="SdtsRecord"/> whose backing store is a media
/// <see cref="Container"/> (standard frames + audio + <see cref="Save"/>). The typed SDTS_* accessors
/// come from the base; genre/mood/bpm/rating and persistence come from the container. Non-sealed so a
/// consumer can derive (e.g. a downstream <c>SgdtsFile : SdtsFile</c>). The binding packages add the static
/// <c>Open</c> and <c>Edit</c> members for their formats.
/// </summary>
public partial class SdtsFile : SdtsRecord, IDisposable
{
    /// <summary>The media container (standard frames + audio + Save). Never null.</summary>
    public ISdtsContainer Container { get; }

    /// <summary>Creates a file-backed gateway over <paramref name="container"/>; the SDTS_* field source
    /// is the container's user-text region (<see cref="ISdtsContainer.UserText"/>).</summary>
    public SdtsFile(ISdtsContainer container)
        : base((container ?? throw new ArgumentNullException(nameof(container))).UserText)
        => Container = container;

    /// <summary>Persists via <see cref="Container"/>.</summary>
    public void Save() => Container.Save();

    /// <inheritdoc />
    public void Dispose()
    {
        Container.Dispose();
        GC.SuppressFinalize(this);
    }
}
