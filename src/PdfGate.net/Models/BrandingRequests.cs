namespace PdfGate.net.Models;

/// <summary>
///     Request payload used to create a branding.
/// </summary>
/// <remarks>
///     A branding is a logo and an optional colour. An envelope with a
///     branding shows them in its signing emails, on its signing page and in
///     its audit log, in place of the PDFGate logo and colours.
/// </remarks>
public sealed record CreateBrandingRequest
{
    /// <summary>
    ///     Name of the branding, up to 100 characters.
    /// </summary>
    public required string Name
    {
        get;
        init;
    }

    /// <summary>
    ///     Logo file. A PNG or JPG file of 200 KB or less, with a width and a
    ///     height of up to 2000 pixels each. The stream is owned by the
    ///     caller.
    /// </summary>
    public required PdfGateFile Logo
    {
        get;
        init;
    }

    /// <summary>
    ///     Colour of the buttons and links as a hex value such as
    ///     <c>#0055d4</c>. It must be dark enough for white text.
    /// </summary>
    public string? PrimaryColor
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether this branding is the default one. The default branding is
    ///     used for every envelope created without a branding id.
    /// </summary>
    public bool? IsDefault
    {
        get;
        init;
    }

    /// <summary>
    ///     Custom metadata attached to the branding.
    /// </summary>
    public object? Metadata
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to fetch a branding by ID.
/// </summary>
public sealed record GetBrandingRequest
{
    /// <summary>
    ///     Branding identifier.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to update a branding.
/// </summary>
/// <remarks>
///     Only the properties that are set change. A change applies to every
///     envelope that uses the branding, including envelopes that were already
///     sent.
/// </remarks>
public sealed record UpdateBrandingRequest
{
    /// <summary>
    ///     Branding identifier.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }

    /// <summary>
    ///     New name of the branding, up to 100 characters.
    /// </summary>
    public string? Name
    {
        get;
        init;
    }

    /// <summary>
    ///     New logo file. A PNG or JPG file of 200 KB or less, with a width
    ///     and a height of up to 2000 pixels each. The stream is owned by the
    ///     caller. The URL of a replaced logo keeps working. Its ending
    ///     follows the file type, so it changes when a PNG is replaced with a
    ///     JPG. The new image can take up to 10 minutes to appear.
    /// </summary>
    public PdfGateFile? Logo
    {
        get;
        init;
    }

    /// <summary>
    ///     New colour as a hex value such as <c>#0055d4</c>. An empty string
    ///     removes the colour. Null leaves the colour as it is.
    /// </summary>
    public string? PrimaryColor
    {
        get;
        init;
    }

    /// <summary>
    ///     Whether this branding is the default one.
    /// </summary>
    public bool? IsDefault
    {
        get;
        init;
    }

    /// <summary>
    ///     New custom metadata. It replaces the whole metadata object.
    /// </summary>
    public object? Metadata
    {
        get;
        init;
    }
}

/// <summary>
///     Request payload used to delete a branding.
/// </summary>
public sealed record DeleteBrandingRequest
{
    /// <summary>
    ///     Identifier of the branding to delete.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }
}
