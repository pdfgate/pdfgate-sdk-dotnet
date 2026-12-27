using System.Text.Json;

namespace PdfGate.net.Models;

/// <summary>
///     Branding metadata returned by the branding endpoints.
/// </summary>
public sealed record PdfGateBranding
{
    /// <summary>
    ///     Branding identifier.
    /// </summary>
    public string Id
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Name of the branding.
    /// </summary>
    public string Name
    {
        get;
        init;
    } = string.Empty;

    /// <summary>
    ///     Whether this branding is the default one. The default branding is
    ///     used for every envelope created without a branding id.
    /// </summary>
    public bool IsDefault
    {
        get;
        init;
    }

    /// <summary>
    ///     Public URL of the logo. The URL of a replaced logo keeps working.
    ///     Its ending follows the file type, so it changes when a PNG is
    ///     replaced with a JPG.
    /// </summary>
    public string? LogoUrl
    {
        get;
        init;
    }

    /// <summary>
    ///     Width of the logo in pixels.
    /// </summary>
    public int? LogoWidth
    {
        get;
        init;
    }

    /// <summary>
    ///     Height of the logo in pixels.
    /// </summary>
    public int? LogoHeight
    {
        get;
        init;
    }

    /// <summary>
    ///     Colour of the buttons and links as a hex value. Null when the
    ///     branding has no colour.
    /// </summary>
    public string? PrimaryColor
    {
        get;
        init;
    }

    /// <summary>
    ///     Custom metadata attached to the branding.
    /// </summary>
    public JsonElement? Metadata
    {
        get;
        init;
    }

    /// <summary>
    ///     Branding creation timestamp.
    /// </summary>
    public DateTimeOffset? CreatedAt
    {
        get;
        init;
    }

    /// <summary>
    ///     Branding last update timestamp.
    /// </summary>
    public DateTimeOffset? UpdatedAt
    {
        get;
        init;
    }
}

/// <summary>
///     List of brandings returned by the list brandings endpoint, newest
///     first.
/// </summary>
public sealed record PdfGateBrandingList
{
    /// <summary>
    ///     Brandings of the account.
    /// </summary>
    public IReadOnlyList<PdfGateBranding> Brandings
    {
        get;
        init;
    } = [];
}
