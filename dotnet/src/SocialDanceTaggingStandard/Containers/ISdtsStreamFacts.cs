namespace SocialDanceTaggingStandard.Containers;

/// <summary>A container that tells the codec, format, channels and sample size of its audio.</summary>
/// <remarks>Separate from <see cref="ISdtsContainer"/>, so a consumer's own container does not have to implement
/// it.</remarks>
public interface ISdtsStreamFacts
{
    /// <summary>The facts as the file stated them when it was opened. Throws <see cref="ObjectDisposedException"/>
    /// after the container is disposed.</summary>
    SdtsStreamFacts StreamFacts { get; }
}
