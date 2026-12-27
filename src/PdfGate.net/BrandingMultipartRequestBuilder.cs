using System.Text.Json;

using PdfGate.net.Models;

namespace PdfGate.net;

/// <summary>
///     Builds multipart request content for the branding endpoints.
/// </summary>
internal sealed class BrandingMultipartRequestBuilder(
    PdfGateFile logo,
    string? name,
    string? primaryColor,
    bool? isDefault,
    object? metadata,
    JsonSerializerOptions jsonOptions)
{
    private readonly MultipartFormDataWriter _writer = new(jsonOptions);

    /// <summary>
    ///     Builds a multipart form payload with the logo and the given fields.
    /// </summary>
    /// <returns>Multipart form content matching the branding API contract.</returns>
    public MultipartFormDataContent Build()
    {
        var form = new MultipartFormDataContent();

        _writer.AddFileIfNotNull(form, logo, "logo");
        _writer.AddStringIfNotNull(form, name, "name");

        // An empty primaryColor value is sent on purpose: it removes the
        // colour of the branding.
        _writer.AddStringIfNotNull(form, primaryColor, "primaryColor");

        if (isDefault.HasValue)
            _writer.AddString(form, isDefault.Value ? "true" : "false",
                "isDefault");

        _writer.AddJsonIfNotNull(form, metadata, "metadata");

        return form;
    }
}
