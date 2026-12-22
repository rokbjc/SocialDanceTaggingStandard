namespace SocialDanceTaggingStandard.Containers;

/// <summary>Why a container refuses a value.</summary>
public enum RefusalReason
{
    /// <summary>The format has no place for the field.</summary>
    NoHome = 1,

    /// <summary>The container reads the format only and writes nothing.</summary>
    ReadOnlyFormat = 2,

    /// <summary>The key cannot be spelled in the format, for example a description on a comment that has none.</summary>
    KeyNotRepresentable = 3,

    /// <summary>The value cannot be stored in the field, for example a rating of an owner the format does not
    /// keep.</summary>
    ValueNotRepresentable = 4,
}

/// <summary>A container refused to write a field, before anything reached the file. A caller can check
/// <see cref="ISdtsContainer.Capabilities"/> first to avoid it.</summary>
public sealed class SdtsFieldNotSupportedException : NotSupportedException
{
    /// <summary>A refusal of <paramref name="field"/>, a key, frame or member name, in <paramref name="format"/>.</summary>
    public SdtsFieldNotSupportedException(TagFormat format, string field, RefusalReason reason)
        : this(format, field, null, reason, DefaultMessage(format, field, reason))
    {
    }

    /// <summary>A refusal of <paramref name="field"/> in <paramref name="format"/>, with <paramref name="message"/> in
    /// place of the default text.</summary>
    public SdtsFieldNotSupportedException(TagFormat format, string field, RefusalReason reason, string message)
        : this(format, field, null, reason, message)
    {
    }

    /// <summary>A refusal of the standard field <paramref name="fieldId"/> in <paramref name="format"/>.</summary>
    public SdtsFieldNotSupportedException(TagFormat format, FieldId fieldId, RefusalReason reason)
        : this(format, CheckedValue(fieldId), fieldId, reason, DefaultMessage(format, fieldId.Value, reason))
    {
    }

    private SdtsFieldNotSupportedException(TagFormat format, string field, FieldId? fieldId, RefusalReason reason, string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrEmpty(field);
        Format = format;
        Field = field;
        FieldId = fieldId;
        Reason = reason;
    }

    /// <summary>The tag format of the container that refused.</summary>
    public TagFormat Format { get; }

    /// <summary>The refused key, frame or member, as the caller named it.</summary>
    public string Field { get; }

    /// <summary>The standard field, when the refused value is one; null for a consumer's own key.</summary>
    public FieldId? FieldId { get; }

    /// <summary>Why the value was refused.</summary>
    public RefusalReason Reason { get; }

    private static string CheckedValue(FieldId fieldId)
    {
        ArgumentException.ThrowIfNullOrEmpty(fieldId.Value, nameof(fieldId));
        return fieldId.Value;
    }

    private static string DefaultMessage(TagFormat format, string field, RefusalReason reason) =>
        $"A {format} container cannot write '{field}' ({reason}); nothing was changed.";
}
