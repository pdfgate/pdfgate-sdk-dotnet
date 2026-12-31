using System.Text.Json.Serialization;

namespace PdfGate.net.Models;

/// <summary>
///     Request payload used to create a signing template.
/// </summary>
/// <remarks>
///     A signing template holds one or more documents with their fillable
///     fields and roles, and is sent for signing more than once. The template
///     gets its own copy of each source document, so a later change or
///     deletion of a source document does not change the template.
/// </remarks>
public sealed record CreateSigningTemplateRequest
{
    /// <summary>
    ///     Name of the signing template.
    /// </summary>
    public required string Name
    {
        get;
        init;
    }

    /// <summary>
    ///     The stored documents to copy into the template.
    /// </summary>
    public required IReadOnlyList<SigningTemplateDocument> Documents
    {
        get;
        init;
    }

    /// <summary>
    ///     Custom metadata attached to the signing template.
    /// </summary>
    public object? Metadata
    {
        get;
        init;
    }
}

/// <summary>
///     A stored document that a signing template takes a copy of.
/// </summary>
public sealed record SigningTemplateDocument
{
    /// <summary>
    ///     Identifier of a stored document with fillable fields. The template
    ///     gets its own copy of the document and of its fields.
    /// </summary>
    public required string SourceDocumentId
    {
        get;
        init;
    }

    /// <summary>
    ///     Name of the document inside the signing template and its
    ///     envelopes.
    /// </summary>
    public required string Name
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to list the signing templates of the account.
/// </summary>
public sealed record ListSigningTemplatesRequest
{
    /// <summary>
    ///     Page to return, starting from 1. Defaults to 1.
    /// </summary>
    public int? Page
    {
        get;
        init;
    }

    /// <summary>
    ///     Signing templates per page, from 1 to 100. Defaults to 20.
    /// </summary>
    public int? Limit
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to fetch a signing template by ID.
/// </summary>
public sealed record GetSigningTemplateRequest
{
    /// <summary>
    ///     Signing template identifier.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to update a signing template.
/// </summary>
/// <remarks>
///     Only the properties that are set change, and at least one of
///     <see cref="Name" />, <see cref="Metadata" /> and
///     <see cref="Documents" /> is needed. Envelopes created before the
///     update keep their own documents and their template version.
/// </remarks>
public sealed record UpdateSigningTemplateRequest
{
    /// <summary>
    ///     Signing template identifier.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }

    /// <summary>
    ///     New name of the signing template.
    /// </summary>
    public string? Name
    {
        get;
        init;
    }

    /// <summary>
    ///     New custom metadata. It replaces the stored metadata as a whole.
    /// </summary>
    public object? Metadata
    {
        get;
        init;
    }

    /// <summary>
    ///     The stored documents that replace the documents of the template.
    ///     Every document of the template is replaced with a new copy, and
    ///     each new document gets a new document id.
    /// </summary>
    public IReadOnlyList<SigningTemplateDocument>? Documents
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to delete a signing template.
/// </summary>
public sealed record DeleteSigningTemplateRequest
{
    /// <summary>
    ///     Identifier of the signing template to delete.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to create an envelope from a signing template.
/// </summary>
/// <remarks>
///     The properties are the ones of <see cref="CreateEnvelopeRequest" />
///     with one difference. A document is named with the document id it has
///     in the template, in place of a source document id. The request must
///     include every document of the template, each one once. Every recipient
///     needs a <see cref="EnvelopeRecipient.Role" /> of that document, and
///     every role needs exactly one recipient.
/// </remarks>
public sealed record CreateSigningTemplateEnvelopeRequest
{
    /// <summary>
    ///     Signing template identifier. It goes in the URL of the request,
    ///     not in its body.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }

    /// <summary>
    ///     Every document of the signing template, each one once.
    /// </summary>
    public IReadOnlyList<SigningTemplateEnvelopeDocument> Documents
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
///     Document included in a create envelope from signing template request.
/// </summary>
public sealed record SigningTemplateEnvelopeDocument
{
    /// <summary>
    ///     The document id of the document in the signing template.
    /// </summary>
    public required string DocumentId
    {
        get;
        init;
    }

    /// <summary>
    ///     Name of the document in the envelope. Defaults to its name in the
    ///     template.
    /// </summary>
    public string? Name
    {
        get;
        init;
    }

    /// <summary>
    ///     One recipient for each role of the template document. Every
    ///     recipient needs its <see cref="EnvelopeRecipient.Role" /> set to
    ///     the role it takes.
    /// </summary>
    public IReadOnlyList<EnvelopeRecipient> Recipients
    {
        get;
        init;
    } = [];
}
