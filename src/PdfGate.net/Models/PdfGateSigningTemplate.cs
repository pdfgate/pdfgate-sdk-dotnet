using System.Text.Json;
using System.Text.Json.Serialization;

namespace PdfGate.net.Models;

/// <summary>
///     Signing template metadata returned by the signing template endpoints.
///     A signing template holds one or more documents with fillable fields
///     and roles, and is sent for signing more than once. Each envelope
///     created from it gets its own copy of the documents.
/// </summary>
public sealed record PdfGateSigningTemplate
{
    /// <summary>
    ///     Signing template identifier.
    /// </summary>
    public string Id
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Name of the signing template.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Version of the template that the latest envelope was created
    ///     from. Null until the first envelope is created from the template.
    /// </summary>
    public int? Version
    {
        get;
        init;
    }

    /// <summary>
    ///     Documents of the signing template.
    /// </summary>
    public IReadOnlyList<SigningTemplateDocumentResponse> Documents
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     Custom metadata attached to the signing template.
    /// </summary>
    public JsonElement? Metadata
    {
        get;
        init;
    }

    /// <summary>
    ///     Signing template creation timestamp.
    /// </summary>
    public DateTimeOffset? CreatedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Signing template last update timestamp. Null when the template
    ///     was never updated.
    /// </summary>
    public DateTimeOffset? UpdatedAt
    {
        get;
        init;
    }
}

/// <summary>
///     Signing template document metadata returned by the API.
/// </summary>
public sealed record SigningTemplateDocumentResponse
{
    /// <summary>
    ///     The identifier to send as the document id when an envelope is
    ///     created from the template.
    /// </summary>
    public string DocumentId
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Name of the document inside the signing template.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Roles of the document. Every role needs one recipient in an
    ///     envelope created from the template.
    /// </summary>
    public IReadOnlyList<SigningTemplateRoleResponse> Roles
    {
        get;
        init;
    } = [];
}

/// <summary>
///     A role of a signing template document, with the fields its recipient
///     fills in.
/// </summary>
public sealed record SigningTemplateRoleResponse
{
    /// <summary>
    ///     The role to send for the recipient who takes this place.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Fields the recipient of this role fills in.
    /// </summary>
    public IReadOnlyList<SigningTemplateFieldResponse> Fields
    {
        get;
        init;
    } = [];
}

/// <summary>
///     A field of a signing template. Everything after
///     <see cref="Required" /> is null when it is not set on the field.
/// </summary>
public sealed record SigningTemplateFieldResponse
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
    ///     Whether the recipient must fill in the field.
    /// </summary>
    public bool Required
    {
        get;
        init;
    }

    /// <summary>
    ///     Page of the document the field is on, starting from 1.
    /// </summary>
    public int? Page
    {
        get;
        init;
    }

    /// <summary>
    ///     Description of the field.
    /// </summary>
    public string? Description
    {
        get;
        init;
    }

    /// <summary>
    ///     Date and time format of a date, time or datetime field.
    /// </summary>
    public string? Format
    {
        get;
        init;
    }

    /// <summary>
    ///     Maximum number of characters of the field.
    /// </summary>
    public int? MaxLength
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether the field is read-only for the recipient.
    /// </summary>
    public bool? Disabled
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether a datetime field is filled in with the date and time of
    ///     signing.
    /// </summary>
    public bool? AutoFill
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
    ///     The value the field starts with. It can be any JSON value.
    /// </summary>
    public JsonElement? Value
    {
        get;
        init;
    }

    /// <summary>
    ///     Choices of a select or radio field. Null when the field has none.
    /// </summary>
    public IReadOnlyList<SigningTemplateFieldOptionResponse>? Options
    {
        get;
        init;
    }
}

/// <summary>
///     One choice of a select or radio field of a signing template.
/// </summary>
public sealed record SigningTemplateFieldOptionResponse
{
    /// <summary>
    ///     Label of the choice.
    /// </summary>
    public string Label
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Value of the choice. It can be any JSON value.
    /// </summary>
    public JsonElement? Value
    {
        get;
        init;
    }

    /// <summary>
    ///     Page of a radio button, starting from 1.
    /// </summary>
    public int? Page
    {
        get;
        init;
    }

    /// <summary>
    ///     Value of a radio button.
    /// </summary>
    public string? ButtonValue
    {
        get;
        init;
    }
}

/// <summary>
///     List of signing templates returned by the list signing templates
///     endpoint, newest first.
/// </summary>
public sealed record PdfGateSigningTemplateList
{
    /// <summary>
    ///     Signing templates of the page.
    /// </summary>
    public IReadOnlyList<PdfGateSigningTemplate> SigningTemplates
    {
        get;
        init;
    } = [];

    /// <summary>
    ///     Pagination of the list.
    /// </summary>
    public SigningTemplatePagination Pagination
    {
        get;
        init;
    } = new();
}

/// <summary>
///     Pagination of a list of signing templates.
/// </summary>
public sealed record SigningTemplatePagination
{
    /// <summary>
    ///     Page that was returned, starting from 1.
    /// </summary>
    public int Page
    {
        get;
        init;
    }

    /// <summary>
    ///     Signing templates per page.
    /// </summary>
    public int Limit
    {
        get;
        init;
    }

    /// <summary>
    ///     Number of signing templates of the account.
    /// </summary>
    public int TotalRecords
    {
        get;
        init;
    }

    /// <summary>
    ///     Number of pages.
    /// </summary>
    public int TotalPages
    {
        get;
        init;
    }
}
