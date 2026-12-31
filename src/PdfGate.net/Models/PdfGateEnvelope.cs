using System.Text.Json;
using System.Text.Json.Serialization;

namespace PdfGate.net.Models;

/// <summary>
///     Envelope metadata returned by the create envelope endpoint.
/// </summary>
public sealed record PdfGateEnvelope
{
    /// <summary>
    ///     Envelope identifier.
    /// </summary>
    public string Id
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Envelope status.
    /// </summary>
    [JsonConverter(typeof(NullableEnvelopeStatusJsonConverter))]
    public EnvelopeStatus? Status
    {
        get;
        init;
    }

    /// <summary>
    ///     Documents in the envelope.
    /// </summary>
    public IReadOnlyList<EnvelopeDocumentResponse> Documents
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     Envelope creation timestamp.
    /// </summary>
    public DateTimeOffset? CreatedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     When the envelope will expire if it is not completed.
    /// </summary>
    public DateTimeOffset? ExpiresAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Envelope completion timestamp.
    /// </summary>
    public DateTimeOffset? CompletedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Envelope expiration timestamp.
    /// </summary>
    public DateTimeOffset? ExpiredAt
    {
        get;
        init;
    }

    /// <summary>
    ///     When the envelope was voided, if applicable.
    /// </summary>
    public DateTimeOffset? VoidedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Reason provided when the envelope was voided, if any.
    /// </summary>
    public string? VoidReason
    {
        get;
        init;
    }

    /// <summary>
    ///     Custom metadata attached to the envelope.
    /// </summary>
    public JsonElement? Metadata
    {
        get;
        init;
    }

    /// <summary>
    ///     Identifier of the branding the envelope uses. Null when the
    ///     envelope has no branding.
    /// </summary>
    public string? BrandingId
    {
        get;
        init;
    }

    /// <summary>
    ///     Subject of the signature request email set on the envelope, if
    ///     any.
    /// </summary>
    public string? RequestSubject
    {
        get;
        init;
    }

    /// <summary>
    ///     Message of the signature request and reminder emails set on the
    ///     envelope, if any.
    /// </summary>
    public string? RequestNote
    {
        get;
        init;
    }

    /// <summary>
    ///     Viewers of the envelope. Empty when the envelope has none.
    /// </summary>
    public IReadOnlyList<EnvelopeViewerResponse> Viewers
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     The signing template the envelope was created from. Null when the
    ///     envelope was not created from a signing template.
    /// </summary>
    public EnvelopeTemplateResponse? Template
    {
        get;
        init;
    }
}

/// <summary>
///     The signing template an envelope was created from.
/// </summary>
public sealed record EnvelopeTemplateResponse
{
    /// <summary>
    ///     Identifier of the signing template.
    /// </summary>
    public string Id
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Version of the signing template when the envelope was created.
    /// </summary>
    public int Version
    {
        get;
        init;
    }
}

/// <summary>
///     Envelope viewer metadata returned by the API. A viewer does not sign
///     and is emailed a link to the signed documents and their audit logs
///     when a document of the envelope is completed.
/// </summary>
public sealed record EnvelopeViewerResponse
{
    /// <summary>
    ///     Viewer email address.
    /// </summary>
    public string Email
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Viewer display name.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Link to the signed documents and their audit logs. Present once a
    ///     document of the envelope is completed.
    /// </summary>
    public string? PreviewLink
    {
        get;
        init;
    }
}

/// <summary>
///     Envelope document metadata returned by the API.
/// </summary>
public sealed record EnvelopeDocumentResponse
{
    /// <summary>
    ///     Identifier of the source document.
    /// </summary>
    public string SourceDocumentId
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Identifier of the signed document, when available.
    /// </summary>
    public string? SignedDocumentId
    {
        get;
        init;
    }

    /// <summary>
    ///     Identifier of the audit log document, available once the document
    ///     is completed.
    /// </summary>
    public string? AuditLogDocumentId
    {
        get;
        init;
    }

    /// <summary>
    ///     Recipients assigned to the document.
    /// </summary>
    public IReadOnlyList<EnvelopeRecipientResponse> Recipients
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     Envelope document status.
    /// </summary>
    [JsonConverter(typeof(NullableEnvelopeDocumentStatusJsonConverter))]
    public EnvelopeDocumentStatus? Status
    {
        get;
        init;
    }

    /// <summary>
    ///     Completion timestamp for the document.
    /// </summary>
    public DateTimeOffset? CompletedAt
    {
        get;
        init;
    }
}

/// <summary>
///     Envelope recipient metadata returned by the API.
/// </summary>
public sealed record EnvelopeRecipientResponse
{
    /// <summary>
    ///     Recipient email address.
    /// </summary>
    public string Email
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Identifier of the stored recipient this recipient was created
    ///     from, if any.
    /// </summary>
    public string? RecipientId
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether the recipient signs through embedded signing. Embedded
    ///     recipients receive no emails and have no signing link.
    /// </summary>
    public bool Embedded
    {
        get;
        init;
    }

    /// <summary>
    ///     Signing order of the recipient, starting from 1. Recipients sign
    ///     one after another in this order and a recipient is activated once
    ///     everyone with a lower value has signed. Recipients with the same
    ///     value can sign in parallel. Null when the document has no signing
    ///     order and all recipients can sign immediately.
    /// </summary>
    public int? SigningOrder
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether the recipient is signed automatically with their stored
    ///     signature when their turn to sign comes, with no signing session
    ///     or email.
    /// </summary>
    public bool AutoSign
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether the recipient is emailed the signed document when the
    ///     document completes.
    /// </summary>
    public bool SendSignedCopy
    {
        get;
        init;
    }

    /// <summary>
    ///     Recipient status.
    /// </summary>
    [JsonConverter(typeof(NullableDocumentRecipientStatusJsonConverter))]
    public DocumentRecipientStatus? Status
    {
        get;
        init;
    }

    /// <summary>
    ///     Timestamp at which the recipient signed the document.
    /// </summary>
    public DateTimeOffset? SignedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Timestamp at which the recipient viewed the document.
    /// </summary>
    public DateTimeOffset? ViewedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     The time it became the recipient's turn to sign. Null until the
    ///     recipient is activated.
    /// </summary>
    public DateTimeOffset? ActivatedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Fields available to the recipient.
    /// </summary>
    public IReadOnlyList<EnvelopeFieldResponse> Fields
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     Link the recipient uses to sign. Present while the recipient still needs to sign.
    /// </summary>
    public string? SigningLink
    {
        get;
        init;
    }

    /// <summary>
    ///     Link to preview the signed document. Present once the recipient has signed.
    /// </summary>
    public string? PreviewLink
    {
        get;
        init;
    }

    /// <summary>
    ///     Subject of the signature request email set for this recipient
    ///     only, if any.
    /// </summary>
    public string? RequestSubject
    {
        get;
        init;
    }

    /// <summary>
    ///     Message of the signature request and reminder emails set for this
    ///     recipient only, if any.
    /// </summary>
    public string? RequestNote
    {
        get;
        init;
    }
}

/// <summary>
///     Envelope field metadata returned by the API.
/// </summary>
public sealed record EnvelopeFieldResponse
{
    /// <summary>
    ///     Field name.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Field type.
    /// </summary>
    [JsonConverter(typeof(NullableDocumentFieldTypeJsonConverter))]
    public DocumentFieldType? Type
    {
        get;
        init;
    }

    /// <summary>
    ///     Field value.
    /// </summary>
    public JsonElement? Value
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether the field is checked.
    /// </summary>
    public bool? Checked
    {
        get;
        init;
    }

    /// <summary>
    ///     IANA timezone of the stored value. For datetime fields the value is normalized to
    ///     UTC, so this is "UTC" once a value is captured.
    /// </summary>
    public string? Timezone
    {
        get;
        init;
    }

    /// <summary>
    ///     Where the value originated: "server" for auto-filled fields or "user" for values
    ///     submitted by the recipient.
    /// </summary>
    public string? Source
    {
        get;
        init;
    }

    /// <summary>
    ///     Original value as submitted by the recipient, before UTC normalization (datetime fields).
    /// </summary>
    public string? UserValue
    {
        get;
        init;
    }

    /// <summary>
    ///     IANA timezone the recipient submitted the value in (datetime fields).
    /// </summary>
    public string? UserTimezone
    {
        get;
        init;
    }
}

/// <summary>
///     Status values returned by the API for envelope processing.
/// </summary>
[JsonConverter(typeof(EnvelopeStatusJsonConverter))]
public enum EnvelopeStatus
{
    /// <summary>
    ///     The envelope is a draft and has not been created yet.
    /// </summary>
    Draft,

    /// <summary>
    ///     The envelope has been created.
    /// </summary>
    Created,

    /// <summary>
    ///     The envelope is currently in progress.
    /// </summary>
    InProgress,

    /// <summary>
    ///     The envelope has been completed.
    /// </summary>
    Completed,

    /// <summary>
    ///     The envelope has expired.
    /// </summary>
    Expired,

    /// <summary>
    ///     The envelope was voided (cancelled) by the sender.
    /// </summary>
    Voided
}

/// <summary>
///     Status values returned by the API for envelope documents.
/// </summary>
[JsonConverter(typeof(EnvelopeDocumentStatusJsonConverter))]
public enum EnvelopeDocumentStatus
{
    /// <summary>
    ///     The document is pending.
    /// </summary>
    Pending,

    /// <summary>
    ///     The document has expired.
    /// </summary>
    Expired,

    /// <summary>
    ///     The document was voided before all recipients signed.
    /// </summary>
    Voided,

    /// <summary>
    ///     The document has been sent for signing.
    /// </summary>
    SentForSigning,

    /// <summary>
    ///     Signing is currently in progress.
    /// </summary>
    SigningInProgress,

    /// <summary>
    ///     Signing failed.
    /// </summary>
    SigningFailed,

    /// <summary>
    ///     The document has been completed.
    /// </summary>
    Completed
}

/// <summary>
///     Status values returned by the API for envelope recipients.
/// </summary>
[JsonConverter(typeof(DocumentRecipientStatusJsonConverter))]
public enum DocumentRecipientStatus
{
    /// <summary>
    ///     The recipient has not signed yet.
    /// </summary>
    Pending,

    /// <summary>
    ///     The recipient has expired.
    /// </summary>
    Expired,

    /// <summary>
    ///     The recipient was voided before signing.
    /// </summary>
    Voided,

    /// <summary>
    ///     The recipient has signed.
    /// </summary>
    Signed
}

/// <summary>
///     Field types returned by the API for envelope fields.
/// </summary>
[JsonConverter(typeof(DocumentFieldTypeJsonConverter))]
public enum DocumentFieldType
{
    /// <summary>
    ///     Signature field.
    /// </summary>
    Signature,

    /// <summary>
    ///     Text field.
    /// </summary>
    Text,

    /// <summary>
    ///     Number field.
    /// </summary>
    Number,

    /// <summary>
    ///     Text area field.
    /// </summary>
    TextArea,

    /// <summary>
    ///     Date field.
    /// </summary>
    Date,

    /// <summary>
    ///     Time field.
    /// </summary>
    Time,

    /// <summary>
    ///     Date/time field.
    /// </summary>
    Datetime,

    /// <summary>
    ///     Checkbox field.
    /// </summary>
    Checkbox,

    /// <summary>
    ///     Radio button field.
    /// </summary>
    RadioButton,

    /// <summary>
    ///     Select field.
    /// </summary>
    Select
}

internal sealed class EnvelopeStatusJsonConverter
    : JsonConverter<EnvelopeStatus>
{
    public override EnvelopeStatus Read(ref Utf8JsonReader reader,
        Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        return value switch
        {
            "draft" => EnvelopeStatus.Draft,
            "created" => EnvelopeStatus.Created,
            "in_progress" => EnvelopeStatus.InProgress,
            "completed" => EnvelopeStatus.Completed,
            "expired" => EnvelopeStatus.Expired,
            "voided" => EnvelopeStatus.Voided,
            _ => throw new JsonException($"Unknown envelope status: '{value}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer, EnvelopeStatus value,
        JsonSerializerOptions options)
    {
        writer.WriteStringValue(value switch
        {
            EnvelopeStatus.Draft => "draft",
            EnvelopeStatus.Created => "created",
            EnvelopeStatus.InProgress => "in_progress",
            EnvelopeStatus.Completed => "completed",
            EnvelopeStatus.Expired => "expired",
            EnvelopeStatus.Voided => "voided",
            _ => throw new JsonException(
                $"Unknown envelope status value: '{value}'.")
        });
    }
}

internal abstract class NullableStructJsonConverter<T>
    : JsonConverter<T?> where T : struct
{
    protected abstract JsonConverter<T> InnerConverter
    {
        get;
    }

    public override T? Read(ref Utf8JsonReader reader,
        Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        try
        {
            return InnerConverter.Read(ref reader, typeof(T), options);
        }
        catch (JsonException)
        {
            // Forward compatibility: an unrecognized value from the API (e.g. a newly
            // added enum member) is surfaced as null instead of failing the whole response.
            return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, T? value,
        JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        InnerConverter.Write(writer, value.Value, options);
    }
}

internal sealed class NullableEnvelopeStatusJsonConverter
    : NullableStructJsonConverter<EnvelopeStatus>
{
    protected override JsonConverter<EnvelopeStatus> InnerConverter
    {
        get;
    } = new EnvelopeStatusJsonConverter();
}

internal sealed class EnvelopeDocumentStatusJsonConverter
    : JsonConverter<EnvelopeDocumentStatus>
{
    public override EnvelopeDocumentStatus Read(ref Utf8JsonReader reader,
        Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        return value switch
        {
            "pending" => EnvelopeDocumentStatus.Pending,
            "expired" => EnvelopeDocumentStatus.Expired,
            "voided" => EnvelopeDocumentStatus.Voided,
            "sent_for_signing" => EnvelopeDocumentStatus.SentForSigning,
            "signing_in_progress" => EnvelopeDocumentStatus.SigningInProgress,
            "signing_failed" => EnvelopeDocumentStatus.SigningFailed,
            "completed" => EnvelopeDocumentStatus.Completed,
            _ => throw new JsonException(
                $"Unknown envelope document status: '{value}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer,
        EnvelopeDocumentStatus value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value switch
        {
            EnvelopeDocumentStatus.Pending => "pending",
            EnvelopeDocumentStatus.Expired => "expired",
            EnvelopeDocumentStatus.Voided => "voided",
            EnvelopeDocumentStatus.SentForSigning => "sent_for_signing",
            EnvelopeDocumentStatus.SigningInProgress => "signing_in_progress",
            EnvelopeDocumentStatus.SigningFailed => "signing_failed",
            EnvelopeDocumentStatus.Completed => "completed",
            _ => throw new JsonException(
                $"Unknown envelope document status value: '{value}'.")
        });
    }
}

internal sealed class NullableEnvelopeDocumentStatusJsonConverter
    : NullableStructJsonConverter<EnvelopeDocumentStatus>
{
    protected override JsonConverter<EnvelopeDocumentStatus> InnerConverter
    {
        get;
    } = new EnvelopeDocumentStatusJsonConverter();
}

internal sealed class DocumentRecipientStatusJsonConverter
    : JsonConverter<DocumentRecipientStatus>
{
    public override DocumentRecipientStatus Read(ref Utf8JsonReader reader,
        Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        return value switch
        {
            "pending" => DocumentRecipientStatus.Pending,
            "expired" => DocumentRecipientStatus.Expired,
            "voided" => DocumentRecipientStatus.Voided,
            "signed" => DocumentRecipientStatus.Signed,
            _ => throw new JsonException(
                $"Unknown document recipient status: '{value}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer,
        DocumentRecipientStatus value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value switch
        {
            DocumentRecipientStatus.Pending => "pending",
            DocumentRecipientStatus.Expired => "expired",
            DocumentRecipientStatus.Voided => "voided",
            DocumentRecipientStatus.Signed => "signed",
            _ => throw new JsonException(
                $"Unknown document recipient status value: '{value}'.")
        });
    }
}

internal sealed class NullableDocumentRecipientStatusJsonConverter
    : NullableStructJsonConverter<DocumentRecipientStatus>
{
    protected override JsonConverter<DocumentRecipientStatus> InnerConverter
    {
        get;
    } = new DocumentRecipientStatusJsonConverter();
}

internal sealed class DocumentFieldTypeJsonConverter
    : JsonConverter<DocumentFieldType>
{
    public override DocumentFieldType Read(ref Utf8JsonReader reader,
        Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        return value switch
        {
            "signature" => DocumentFieldType.Signature,
            "text" => DocumentFieldType.Text,
            "number" => DocumentFieldType.Number,
            "textarea" => DocumentFieldType.TextArea,
            "date" => DocumentFieldType.Date,
            "time" => DocumentFieldType.Time,
            "datetime" => DocumentFieldType.Datetime,
            "checkbox" => DocumentFieldType.Checkbox,
            "radio" => DocumentFieldType.RadioButton,
            "select" => DocumentFieldType.Select,
            _ => throw new JsonException(
                $"Unknown document field type: '{value}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer, DocumentFieldType value,
        JsonSerializerOptions options)
    {
        writer.WriteStringValue(value switch
        {
            DocumentFieldType.Signature => "signature",
            DocumentFieldType.Text => "text",
            DocumentFieldType.Number => "number",
            DocumentFieldType.TextArea => "textarea",
            DocumentFieldType.Date => "date",
            DocumentFieldType.Time => "time",
            DocumentFieldType.Datetime => "datetime",
            DocumentFieldType.Checkbox => "checkbox",
            DocumentFieldType.RadioButton => "radio",
            DocumentFieldType.Select => "select",
            _ => throw new JsonException(
                $"Unknown document field type value: '{value}'.")
        });
    }
}

internal sealed class NullableDocumentFieldTypeJsonConverter
    : NullableStructJsonConverter<DocumentFieldType>
{
    protected override JsonConverter<DocumentFieldType> InnerConverter
    {
        get;
    } = new DocumentFieldTypeJsonConverter();
}
