namespace SocialDanceTaggingStandard.Containers;

/// <summary>A byte range of a file: from <see cref="Start"/> inclusive to <see cref="End"/> exclusive, never empty.</summary>
public readonly record struct SdtsAudioRange
{
    /// <summary>Throws <see cref="ArgumentOutOfRangeException"/> unless 0 &lt;= <paramref name="start"/> &lt;
    /// <paramref name="end"/>.</summary>
    public SdtsAudioRange(long start, long end)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(end, start);

        Start = start;
        End = end;
    }

    /// <summary>The position of the first byte.</summary>
    public long Start { get; }

    /// <summary>The position after the last byte.</summary>
    public long End { get; }

    /// <summary>The number of bytes.</summary>
    public long Length => End - Start;
}
