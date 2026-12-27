using System.Text.Json.Serialization;

namespace PdfGate.net.Models;

/// <summary>
///     Request payload used for the create envelope endpoint.
/// </summary>
public sealed record CreateEnvelopeRequest
{
    /// <summary>
    ///     Documents to include in the envelope.
    /// </summary>
    public IReadOnlyList<EnvelopeDocument> Documents
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     Name of the requester creating the envelope.
    /// </summary>
    public string RequesterName
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Custom metadata attached to the envelope.
    /// </summary>
    public object? Metadata
    {
        get;
        init;
    }

    /// <summary>
    ///     Days until the envelope and its signing links expire, counted from
    ///     creation (min 1, max 90). Defaults to the account's envelope
    ///     expiration setting.
    /// </summary>
    public int? ExpiresInDays
    {
        get;
        init;
    }

    /// <summary>
    ///     Identifier of the branding whose logo and colour the envelope
    ///     shows in its signing emails, on its signing page and in its audit
    ///     log. Left out, the envelope uses the account's default branding.
    ///     Set <see cref="NoBranding" /> to use no branding at all.
    /// </summary>
    public string? BrandingId
    {
        get;
        init;
    }

    /// <summary>
    ///     Set to true to create the envelope with no branding, even when
    ///     the account has a default branding. It sends
    ///     <c>"brandingId": null</c> and wins over <see cref="BrandingId" />.
    /// </summary>
    [JsonIgnore]
    public bool NoBranding
    {
        get;
        init;
    }

    /// <summary>
    ///     Subject of the signature request email for every recipient. One
    ///     line of up to 200 characters. The placeholders
    ///     <c>{{documentName}}</c>, <c>{{recipientName}}</c> and
    ///     <c>{{requesterName}}</c> are replaced when the email is sent. Any
    ///     other placeholder is refused. The reminder emails use the same
    ///     subject with <c>Reminder:</c> in front.
    /// </summary>
    public string? RequestSubject
    {
        get;
        init;
    }

    /// <summary>
    ///     Message of the signature request and reminder emails for every
    ///     recipient. Plain text of up to 2,000 characters that keeps its
    ///     line breaks. It takes the same placeholders as
    ///     <see cref="RequestSubject" />.
    /// </summary>
    public string? RequestNote
    {
        get;
        init;
    }

    /// <summary>
    ///     Up to 10 people who do not sign. Each viewer gets an email when a
    ///     document of the envelope is completed, with a link to the signed
    ///     documents and their audit logs. A viewer cannot be a recipient of
    ///     the envelope, and viewers cannot be changed after the envelope is
    ///     created.
    /// </summary>
    public IReadOnlyList<EnvelopeViewer>? Viewers
    {
        get;
        init;
    }
}

/// <summary>
///     Viewer included in a create envelope request. A viewer does not sign
///     and is emailed a link to the signed documents and their audit logs
///     when a document of the envelope is completed.
/// </summary>
public sealed record EnvelopeViewer
{
    /// <summary>
    ///     Viewer email address. It cannot be the email of a recipient of
    ///     the envelope or of another viewer.
    /// </summary>
    public required string Email
    {
        get;
        init;
    }

    /// <summary>
    ///     Viewer display name.
    /// </summary>
    public required string Name
    {
        get;
        init;
    }
}

/// <summary>
///     Document included in a create envelope request.
/// </summary>
public sealed record EnvelopeDocument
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
    ///     Display name of the document inside the envelope.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Recipients assigned to the document.
    /// </summary>
    public IReadOnlyList<EnvelopeRecipient> Recipients
    {
        get;
        init;
    } = [];
}

/// <summary>
///     Recipient included in a create envelope request.
///     Provide either <see cref="Email" /> and <see cref="Name" /> for an
///     inline recipient, or <see cref="RecipientId" /> to reuse a stored
///     recipient — never both.
/// </summary>
public sealed record EnvelopeRecipient
{
    /// <summary>
    ///     Recipient email address. Required unless
    ///     <see cref="RecipientId" /> is provided.
    /// </summary>
    public string? Email
    {
        get;
        init;
    }

    /// <summary>
    ///     Recipient display name. Required unless
    ///     <see cref="RecipientId" /> is provided.
    /// </summary>
    public string? Name
    {
        get;
        init;
    }

    /// <summary>
    ///     Identifier of a stored recipient to reuse. Mutually exclusive with
    ///     <see cref="Email" /> and <see cref="Name" />.
    /// </summary>
    public string? RecipientId
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether the recipient signs embedded inside your own application.
    ///     Embedded recipients receive no emails from PDFGate; get their
    ///     signing links via the create embed link endpoint after sending.
    /// </summary>
    public bool? Embedded
    {
        get;
        init;
    }

    /// <summary>
    ///     Signing order of the recipient, starting from 1. Recipients sign
    ///     one after another in this order and a recipient is activated once
    ///     everyone with a lower value has signed. Recipients with the same
    ///     value can sign in parallel. Provide it for every recipient of a
    ///     document or for none. Omitted, all recipients can sign immediately.
    /// </summary>
    public int? SigningOrder
    {
        get;
        init;
    }

    /// <summary>
    ///     Automatic signing. The stored signature of the referenced recipient
    ///     is applied on their behalf when their turn to sign comes, with no
    ///     signing session or email. Requires <see cref="RecipientId" />
    ///     pointing to a recipient with an active stored signature and cannot
    ///     be combined with <see cref="Embedded" />. Every required field of
    ///     the recipient must already have a value before the document is
    ///     sent, except signature and auto-filled date fields.
    /// </summary>
    public bool? AutoSign
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether to email this recipient the signed document when the
    ///     document completes. Defaults to true for recipients who sign
    ///     through the emailed signing link and false for embedded and
    ///     automatic signing recipients.
    /// </summary>
    public bool? SendSignedCopy
    {
        get;
        init;
    }

    /// <summary>
    ///     Optional recipient role.
    /// </summary>
    public string? Role
    {
        get;
        init;
    }

    /// <summary>
    ///     Number of days between signing reminders.
    /// </summary>
    public int? ReminderIntervalDays
    {
        get;
        init;
    }

    /// <summary>
    ///     Maximum number of reminder attempts.
    /// </summary>
    public int? ReminderAttempts
    {
        get;
        init;
    }

    /// <summary>
    ///     Subject of the signature request email for this recipient only.
    ///     It overrides the envelope's <see cref="CreateEnvelopeRequest.RequestSubject" />
    ///     and the default subject.
    /// </summary>
    public string? RequestSubject
    {
        get;
        init;
    }

    /// <summary>
    ///     Message of the signature request and reminder emails for this
    ///     recipient only. It overrides the envelope's
    ///     <see cref="CreateEnvelopeRequest.RequestNote" /> and the default
    ///     text.
    /// </summary>
    public string? RequestNote
    {
        get;
        init;
    }
}
