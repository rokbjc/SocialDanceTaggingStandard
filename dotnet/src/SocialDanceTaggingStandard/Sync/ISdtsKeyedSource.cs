namespace SocialDanceTaggingStandard.Sync;

/// <summary>An <see cref="ISdtsSource"/> that can list the keys its container holds.</summary>
public interface ISdtsKeyedSource : ISdtsSource
{
    /// <summary>
    /// Every key for which <see cref="ISdtsSource.Contains"/> is true, each once, in the order of its first occurrence
    /// in the file; a key added since the file was read comes after them. Each key is spelled as it reads back through
    /// <see cref="ISdtsSource.Get"/>.
    /// </summary>
    IReadOnlyList<TagKey> Keys { get; }
}
