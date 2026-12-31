using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using PdfGate.net.Models;

namespace PdfGate.net;

/// <summary>
///     Client used to interact with the PDFGate HTTP API.
///     Full documentation of the API: https://pdfgate.com/documentation
///     There are 3 types of operations you can perform, and they usually follow
///     this order:
///     1. Create a PDF to operate on: GeneratePdf, and UploadFile will store a
///     new PDF that you can then operate on, and return its Document ID so you
///     can reference it on your transformation requests.
///     2. Transform a PDF: methods like FlattenPdf, ExtractPdfFormData,
///     WatermarkPdf, etc. will transform a PDF in a meaningful way and return
///     the Document ID of the result so you can download it.
///     3. Download a PDF: after you made the transformations you needed on a
///     PDF you can download it with GetFile.
/// </summary>
public sealed class PdfGateClient : IDisposable
{
    private static readonly Uri ProductionApiUri =
        new("https://api.pdfgate.com/");

    private static readonly Uri SandboxApiUri =
        new("https://api-sandbox.pdfgate.com/");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    private readonly PdfGateHttpClient _httpClient;
    private readonly PdfGateRequestTimeouts _requestTimeouts;
    private readonly PdfGateResponseParser _responseParser;

    internal PdfGateClient(string apiKey, HttpMessageHandler httpMessageHandler)
        : this(apiKey, httpMessageHandler, new PdfGateRequestTimeouts())
    {
    }

    internal PdfGateClient(string apiKey, HttpMessageHandler httpMessageHandler,
        PdfGateRequestTimeouts requestTimeouts)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("An API key is required.");

        Guard.ThrowIfNull(httpMessageHandler);
        Guard.ThrowIfNull(requestTimeouts);
        requestTimeouts.Validate();

        Uri baseAddress = GetBaseUriFromApiKey(apiKey);
        _httpClient = new PdfGateHttpClient(apiKey, baseAddress,
            httpMessageHandler, JsonOptions);
        _responseParser = new PdfGateResponseParser(JsonOptions);
        _requestTimeouts = requestTimeouts;
    }

    /// <summary>
    ///     Creates a new <see cref="PdfGateClient" /> instance.
    /// </summary>
    /// <param name="apiKey">The API key for the PDFGate HTTP API; "test_" for sandbox or "live_" for production.</param>
    public PdfGateClient(string apiKey)
        : this(apiKey, new PdfGateRequestTimeouts())
    {
    }

    /// <summary>
    ///     Creates a new <see cref="PdfGateClient" /> instance.
    /// </summary>
    /// <param name="apiKey">The API key for the PDFGate HTTP API; either sandbox or production.</param>
    /// <param name="requestTimeouts">Per-endpoint request timeout configuration.</param>
    internal PdfGateClient(string apiKey, PdfGateRequestTimeouts requestTimeouts)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("An API key is required.");

        Guard.ThrowIfNull(requestTimeouts);
        requestTimeouts.Validate();

        Uri baseAddress = GetBaseUriFromApiKey(apiKey);
        _httpClient = new PdfGateHttpClient(apiKey, baseAddress, JsonOptions);
        _responseParser = new PdfGateResponseParser(JsonOptions);
        _requestTimeouts = requestTimeouts;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private static Uri GetBaseUriFromApiKey(string apiKey)
    {
        if (apiKey.StartsWith("live_", StringComparison.Ordinal))
            return ProductionApiUri;

        if (apiKey.StartsWith("test_", StringComparison.Ordinal))
            return SandboxApiUri;

        throw new ArgumentException(
            "Invalid API key format. Expected to start with 'live_' or 'test_'.",
            nameof(apiKey));
    }

    private static CancellationTokenSource CreateTimeoutTokenSource(
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var cts =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout);
        return cts;
    }

    /// <summary>
    ///     Generates a PDF document from an inline HTML or a URL.
    /// </summary>
    /// <param name="request">Generate PDF request payload. See <see cref="GeneratePdfRequest" />.</param>
    /// <returns>Generated document metadata response.</returns>
    public PdfGateDocumentResponse GeneratePdf(
        GeneratePdfRequest request)
    {
        return GeneratePdf(request, CancellationToken.None);
    }

    /// <summary>
    ///     Generates a PDF document from an inline HTML or a URL.
    /// </summary>
    /// <param name="request">Generate PDF request payload. See <see cref="GeneratePdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Generated document metadata response.</returns>
    public PdfGateDocumentResponse GeneratePdf(
        GeneratePdfRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.GeneratePdf,
            cancellationToken);
        var url = ApiRoutes.GeneratePdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url,
            jsonRequest,
            cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Generates a PDF document from an inline HTML or a URL.
    /// </summary>
    /// <param name="request">Generate PDF request payload. See <see cref="GeneratePdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Generated document metadata response.</returns>
    public async Task<PdfGateDocumentResponse> GeneratePdfAsync(
        GeneratePdfRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.GeneratePdf,
            cancellationToken);
        var url = ApiRoutes.GeneratePdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url,
            jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Creates a signing envelope from previously created source documents.
    ///     Each recipient is given either as an email and name, or as the
    ///     recipientId of a stored recipient. Embedded recipients receive no
    ///     email and get their signing links via
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> after
    ///     sending. Set autoSign on a recipient referenced by recipientId
    ///     with an active stored signature to sign on their behalf when their
    ///     turn comes, with no signing session or email (see
    ///     <see cref="RequestRecipientSignature(RequestRecipientSignatureRequest)" />).
    /// </summary>
    /// <param name="request">Create envelope request payload. See <see cref="CreateEnvelopeRequest" />.</param>
    /// <returns>Created envelope metadata response.</returns>
    public PdfGateEnvelope CreateEnvelope(
        CreateEnvelopeRequest request)
    {
        return CreateEnvelope(request, CancellationToken.None);
    }

    /// <summary>
    ///     Creates a signing envelope from previously created source documents.
    ///     Each recipient is given either as an email and name, or as the
    ///     recipientId of a stored recipient. Embedded recipients receive no
    ///     email and get their signing links via
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> after
    ///     sending. Set autoSign on a recipient referenced by recipientId
    ///     with an active stored signature to sign on their behalf when their
    ///     turn comes, with no signing session or email (see
    ///     <see cref="RequestRecipientSignature(RequestRecipientSignatureRequest)" />).
    /// </summary>
    /// <param name="request">Create envelope request payload. See <see cref="CreateEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created envelope metadata response.</returns>
    public PdfGateEnvelope CreateEnvelope(
        CreateEnvelopeRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateEnvelope;
        var jsonRequest = BuildCreateEnvelopeBody(request);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Creates a signing envelope from previously created source documents.
    ///     Each recipient is given either as an email and name, or as the
    ///     recipientId of a stored recipient. Embedded recipients receive no
    ///     email and get their signing links via
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> after
    ///     sending. Set autoSign on a recipient referenced by recipientId
    ///     with an active stored signature to sign on their behalf when their
    ///     turn comes, with no signing session or email (see
    ///     <see cref="RequestRecipientSignature(RequestRecipientSignatureRequest)" />).
    /// </summary>
    /// <param name="request">Create envelope request payload. See <see cref="CreateEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created envelope metadata response.</returns>
    public async Task<PdfGateEnvelope> CreateEnvelopeAsync(
        CreateEnvelopeRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateEnvelope;
        var jsonRequest = BuildCreateEnvelopeBody(request);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.ParseEnvelope(content, url);
    }

    private static string BuildCreateEnvelopeBody(
        CreateEnvelopeRequest request)
    {
        if (!request.NoBranding)
            return JsonSerializer.Serialize(request, JsonOptions);

        // JsonOptions ignores null values, and the API reads a left-out
        // brandingId as "use the account's default branding". "No branding"
        // needs an explicit null, so it is written on the JSON object.
        JsonObject body = JsonSerializer
            .SerializeToNode(request, JsonOptions)!.AsObject();
        body["brandingId"] = null;

        return body.ToJsonString(JsonOptions);
    }

    /// <summary>
    ///     Sends a previously created envelope to all recipients. Embedded
    ///     recipients receive no email and get their signing links via
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> after
    ///     sending. On documents with a signingOrder only the first
    ///     recipients are emailed; later recipients are activated as earlier
    ///     ones sign.
    /// </summary>
    /// <param name="request">Send envelope request payload. See <see cref="SendEnvelopeRequest" />.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public PdfGateEnvelope SendEnvelope(
        SendEnvelopeRequest request)
    {
        return SendEnvelope(request, CancellationToken.None);
    }

    /// <summary>
    ///     Sends a previously created envelope to all recipients. Embedded
    ///     recipients receive no email and get their signing links via
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> after
    ///     sending. On documents with a signingOrder only the first
    ///     recipients are emailed; later recipients are activated as earlier
    ///     ones sign.
    /// </summary>
    /// <param name="request">Send envelope request payload. See <see cref="SendEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public PdfGateEnvelope SendEnvelope(
        SendEnvelopeRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.SendEnvelope(request.Id);
        var content = _httpClient.PostAsJson(url, "{}",
            cts.Token);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Sends a previously created envelope to all recipients. Embedded
    ///     recipients receive no email and get their signing links via
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> after
    ///     sending. On documents with a signingOrder only the first
    ///     recipients are emailed; later recipients are activated as earlier
    ///     ones sign.
    /// </summary>
    /// <param name="request">Send envelope request payload. See <see cref="SendEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public async Task<PdfGateEnvelope> SendEnvelopeAsync(
        SendEnvelopeRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.SendEnvelope(request.Id);
        var content = await _httpClient.PostAsJsonAsync(url, "{}",
            cts.Token).ConfigureAwait(false);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Gets the current state of an envelope by its identifier.
    /// </summary>
    /// <param name="request">Get envelope request payload. See <see cref="GetEnvelopeRequest" />.</param>
    /// <returns>Current envelope metadata response.</returns>
    public PdfGateEnvelope GetEnvelope(
        GetEnvelopeRequest request)
    {
        return GetEnvelope(request, CancellationToken.None);
    }

    /// <summary>
    ///     Gets the current state of an envelope by its identifier.
    /// </summary>
    /// <param name="request">Get envelope request payload. See <see cref="GetEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Current envelope metadata response.</returns>
    public PdfGateEnvelope GetEnvelope(
        GetEnvelopeRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetEnvelope(request.Id);
        var content = _httpClient.Get(url, cts.Token);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Gets the current state of an envelope by its identifier.
    /// </summary>
    /// <param name="request">Get envelope request payload. See <see cref="GetEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Current envelope metadata response.</returns>
    public async Task<PdfGateEnvelope> GetEnvelopeAsync(
        GetEnvelopeRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetEnvelope(request.Id);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return _responseParser.ParseEnvelope(content, url);
    }


    /// <summary>
    ///     Flatten an interactive PDF into a static, non-editable PDF.
    /// </summary>
    /// <param name="request">Flatten PDF request payload. See <see cref="FlattenPdfRequest" />.</param>
    /// <returns>Flattened document metadata response.</returns>
    public PdfGateDocumentResponse FlattenPdf(
        FlattenPdfRequest request)
    {
        return FlattenPdf(request, CancellationToken.None);
    }

    /// <summary>
    ///     Flatten an interactive PDF into a static, non-editable PDF.
    /// </summary>
    /// <param name="request">Flatten PDF request payload. See <see cref="FlattenPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Flattened document metadata response.</returns>
    public PdfGateDocumentResponse FlattenPdf(
        FlattenPdfRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.FlattenPdf,
            cancellationToken);
        var url = ApiRoutes.FlattenPdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Flatten an interactive PDF into a static, non-editable PDF.
    /// </summary>
    /// <param name="request">Flatten PDF request payload. See <see cref="FlattenPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Flattened document metadata response.</returns>
    public async Task<PdfGateDocumentResponse> FlattenPdfAsync(
        FlattenPdfRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.FlattenPdf,
            cancellationToken);
        var url = ApiRoutes.FlattenPdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Apply a text or image watermark to a PDF.
    /// </summary>
    /// <param name="request">Watermark PDF request payload. See <see cref="WatermarkPdfRequest" />.</param>
    /// <returns>Watermarked document metadata response.</returns>
    public PdfGateDocumentResponse WatermarkPdf(
        WatermarkPdfRequest request)
    {
        return WatermarkPdf(request, CancellationToken.None);
    }

    /// <summary>
    ///     Apply a text or image watermark to a PDF.
    /// </summary>
    /// <param name="request">Watermark PDF request payload. See <see cref="WatermarkPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Watermarked document metadata response.</returns>
    public PdfGateDocumentResponse WatermarkPdf(
        WatermarkPdfRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.WatermarkPdf,
            cancellationToken);
        var url = ApiRoutes.WatermarkPdf;
        var builder = new WatermarkPdfMultipartRequestBuilder(request,
            JsonOptions);
        MultipartFormDataContent form =
            builder.Build();
        var content = _httpClient.PostAsMultipart(url, form,
            cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Apply a text or image watermark to a PDF.
    /// </summary>
    /// <param name="request">Watermark PDF request payload. See <see cref="WatermarkPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Watermarked document metadata response.</returns>
    public async Task<PdfGateDocumentResponse> WatermarkPdfAsync(
        WatermarkPdfRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.WatermarkPdf,
            cancellationToken);
        var url = ApiRoutes.WatermarkPdf;
        var builder = new WatermarkPdfMultipartRequestBuilder(request,
            JsonOptions);
        MultipartFormDataContent form =
            builder.Build();
        var content = await _httpClient.PostAsMultipartAsync(url, form,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Protect a PDF by requiring a password to view it.
    ///     It can further restrict usage of the PDF by disabling:
    ///     - printing
    ///     - copying
    ///     - editing
    ///     The metadata of the document (title, author, etc.) can be kept
    ///     visible, even to users without the password, by disabling the param
    ///     `encryptMetadata` in the request.
    /// </summary>
    /// <param name="request">Protect PDF request payload. See <see cref="ProtectPdfRequest" />.</param>
    /// <returns>Protected document metadata response.</returns>
    public PdfGateDocumentResponse ProtectPdf(
        ProtectPdfRequest request)
    {
        return ProtectPdf(request, CancellationToken.None);
    }

    /// <summary>
    ///     Protect a PDF by requiring a password to view it.
    ///     It can further restrict usage of the PDF by disabling:
    ///     - printing
    ///     - copying
    ///     - editing
    ///     The metadata of the document (title, author, etc.) can be kept
    ///     visible, even to users without the password, by disabling the param
    ///     `encryptMetadata` in the request.
    /// </summary>
    /// <param name="request">Protect PDF request payload. See <see cref="ProtectPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Protected document metadata response.</returns>
    public PdfGateDocumentResponse ProtectPdf(
        ProtectPdfRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.ProtectPdf,
            cancellationToken);
        var url = ApiRoutes.ProtectPdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Protect a PDF by requiring a password to view it.
    ///     It can further restrict usage of the PDF by disabling:
    ///     - printing
    ///     - copying
    ///     - editing
    ///     The metadata of the document (title, author, etc.) can be kept
    ///     visible, even to users without the password, by disabling the param
    ///     `encryptMetadata` in the request.
    /// </summary>
    /// <param name="request">Protect PDF request payload. See <see cref="ProtectPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Protected document metadata response.</returns>
    public async Task<PdfGateDocumentResponse> ProtectPdfAsync(
        ProtectPdfRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.ProtectPdf,
            cancellationToken);
        var url = ApiRoutes.ProtectPdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Reduce a PDF's file size without changing its visual appearence.
    ///     Enable linearization to allow faster streaming when serving the file
    ///     over the network.
    /// </summary>
    /// <param name="request">Compress PDF request payload. See <see cref="CompressPdfRequest" />.</param>
    /// <returns>Compressed document metadata response.</returns>
    public PdfGateDocumentResponse CompressPdf(
        CompressPdfRequest request)
    {
        return CompressPdf(request, CancellationToken.None);
    }

    /// <summary>
    ///     Reduce a PDF's file size without changing its visual appearence.
    ///     Enable linearization to allow faster streaming when serving the file
    ///     over the network.
    /// </summary>
    /// <param name="request">Compress PDF request payload. See <see cref="CompressPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Compressed document metadata response.</returns>
    public PdfGateDocumentResponse CompressPdf(
        CompressPdfRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.CompressPdf,
            cancellationToken);
        var url = ApiRoutes.CompressPdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Reduce a PDF's file size without changing its visual appearence.
    ///     Enable linearization to allow faster streaming when serving the file
    ///     over the network.
    /// </summary>
    /// <param name="request">Compress PDF request payload. See <see cref="CompressPdfRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Compressed document metadata response.</returns>
    public async Task<PdfGateDocumentResponse> CompressPdfAsync(
        CompressPdfRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.CompressPdf,
            cancellationToken);
        var url = ApiRoutes.CompressPdf;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Extract form field data from a fillable PDF and return it as JSON.
    /// </summary>
    /// <param name="request">Extract PDF form data request payload. See <see cref="ExtractPdfFormDataRequest" />.</param>
    /// <returns>JSON object containing extracted form field values.</returns>
    public JsonElement ExtractPdfFormData(
        ExtractPdfFormDataRequest request)
    {
        return ExtractPdfFormData(request, CancellationToken.None);
    }

    /// <summary>
    ///     Extract form field data from a fillable PDF and return it as JSON.
    /// </summary>
    /// <param name="request">Extract PDF form data request payload. See <see cref="ExtractPdfFormDataRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JSON object containing extracted form field values.</returns>
    public JsonElement ExtractPdfFormData(
        ExtractPdfFormDataRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ExtractPdfFormData;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.ParseObject(content, url);
    }

    /// <summary>
    ///     Extract form field data from a fillable PDF and return it as JSON.
    /// </summary>
    /// <param name="request">Extract PDF form data request payload. See <see cref="ExtractPdfFormDataRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JSON object containing extracted form field values.</returns>
    public async Task<JsonElement> ExtractPdfFormDataAsync(
        ExtractPdfFormDataRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ExtractPdfFormData;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.ParseObject(content, url);
    }

    /// <summary>
    ///     Gets metadata for a document by ID.
    /// </summary>
    /// <param name="request">
    ///     GetDocument request payload with the ID of the document to retrieve. See
    ///     <see cref="GetDocumentRequest" />.
    /// </param>
    /// <returns>Document metadata.</returns>
    public PdfGateDocumentResponse GetDocument(
        GetDocumentRequest request)
    {
        return GetDocument(request, CancellationToken.None);
    }

    /// <summary>
    ///     Gets metadata for a document by ID.
    /// </summary>
    /// <param name="request">
    ///     GetDocument request payload with the ID of the document to retrieve. See
    ///     <see cref="GetDocumentRequest" />.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Document metadata.</returns>
    public PdfGateDocumentResponse GetDocument(
        GetDocumentRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetDocument(request.DocumentId,
            request.PreSignedUrlExpiresIn);

        var content = _httpClient.Get(url, cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Gets metadata for a document by ID.
    /// </summary>
    /// <param name="request">
    ///     GetDocument request payload with the ID of the document to retrieve. See
    ///     <see cref="GetDocumentRequest" />.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Document metadata.</returns>
    public async Task<PdfGateDocumentResponse> GetDocumentAsync(
        GetDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetDocument(request.DocumentId,
            request.PreSignedUrlExpiresIn);

        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Gets a file by its ID
    /// </summary>
    /// <param name="request">
    ///     GetFile request payload with the ID of the document to download. See
    ///     <see cref="GetFileRequest" />.
    /// </param>
    /// <returns>A stream to the file's content.</returns>
    public Stream GetFile(
        GetFileRequest request)
    {
        return GetFile(request, CancellationToken.None);
    }

    /// <summary>
    ///     Gets a file by its ID
    /// </summary>
    /// <param name="request">
    ///     GetFile request payload with the ID of the document to download. See
    ///     <see cref="GetFileRequest" />.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A stream to the file's content.</returns>
    public Stream GetFile(
        GetFileRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetFile(request.DocumentId);
        Stream content =
            _httpClient.GetStream(url, cts.Token);

        return content;
    }

    /// <summary>
    ///     Gets a file by its ID
    /// </summary>
    /// <param name="request">
    ///     GetFile request payload with the ID of the document to download. See
    ///     <see cref="GetFileRequest" />.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A stream to the file's content.</returns>
    public async Task<Stream> GetFileAsync(
        GetFileRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetFile(request.DocumentId);
        Stream content =
            await _httpClient.GetStreamAsync(url, cts.Token)
                .ConfigureAwait(false);

        return content;
    }

    /// <summary>
    ///     Upload a PDF file so you can apply any transformation to it.
    ///     The stream passed in the request is owned by the caller so it must
    ///     be disposed by the caller.
    /// </summary>
    /// <param name="request">UploadFile request payload holds the file. See <see cref="UploadFileRequest" />.</param>
    /// <returns>The uploaded document metadata to use to operate on it</returns>
    public PdfGateDocumentResponse UploadFile(
        UploadFileRequest request)
    {
        return UploadFile(request, CancellationToken.None);
    }

    /// <summary>
    ///     Upload a PDF file so you can apply any transformation to it.
    ///     The stream passed in the request is owned by the caller so it must
    ///     be disposed by the caller.
    /// </summary>
    /// <param name="request">UploadFile request payload holds the file. See <see cref="UploadFileRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The uploaded document metadata to use to operate on it</returns>
    public PdfGateDocumentResponse UploadFile(
        UploadFileRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.UploadFile;
        var builder = new UploadFileMultipartRequestBuilder(request,
            JsonOptions);
        MultipartFormDataContent form = builder.Build();

        var response =
            _httpClient.PostAsMultipart(url, form,
                cts.Token);

        return _responseParser.Parse(response, url);
    }

    /// <summary>
    ///     Upload a PDF file so you can apply any transformation to it.
    ///     The stream passed in the request is owned by the caller so it must
    ///     be disposed by the caller.
    /// </summary>
    /// <param name="request">UploadFile request payload holds the file. See <see cref="UploadFileRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The uploaded document metadata to use to operate on it</returns>
    public async Task<PdfGateDocumentResponse> UploadFileAsync(
        UploadFileRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.UploadFile;
        var builder = new UploadFileMultipartRequestBuilder(request,
            JsonOptions);
        MultipartFormDataContent form = builder.Build();

        var response =
            await _httpClient.PostAsMultipartAsync(url, form,
                cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(response, url);
    }

    /// <summary>
    ///     Add interactive form fields to a PDF.
    /// </summary>
    /// <param name="request">Add form fields request payload. See <see cref="AddFormFieldsRequest" />.</param>
    /// <returns>Resulting document metadata response.</returns>
    public PdfGateDocumentResponse AddFormFields(
        AddFormFieldsRequest request)
    {
        return AddFormFields(request, CancellationToken.None);
    }

    /// <summary>
    ///     Add interactive form fields to a PDF.
    /// </summary>
    /// <param name="request">Add form fields request payload. See <see cref="AddFormFieldsRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Resulting document metadata response.</returns>
    public PdfGateDocumentResponse AddFormFields(
        AddFormFieldsRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.FlattenPdf,
            cancellationToken);
        var url = ApiRoutes.AddFormFields;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Add interactive form fields to a PDF.
    /// </summary>
    /// <param name="request">Add form fields request payload. See <see cref="AddFormFieldsRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Resulting document metadata response.</returns>
    public async Task<PdfGateDocumentResponse> AddFormFieldsAsync(
        AddFormFieldsRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts = CreateTimeoutTokenSource(
            _requestTimeouts.FlattenPdf,
            cancellationToken);
        var url = ApiRoutes.AddFormFields;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse(content, url);
    }

    /// <summary>
    ///     Voids (cancels) an envelope in created or in_progress status.
    ///     Recipients who have not signed yet are notified by email and their
    ///     signing links stop working; documents already signed by all
    ///     recipients are not affected. The optional reason is visible to
    ///     recipients. This action cannot be undone.
    /// </summary>
    /// <param name="request">Void envelope request payload. See <see cref="VoidEnvelopeRequest" />.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public PdfGateEnvelope VoidEnvelope(
        VoidEnvelopeRequest request)
    {
        return VoidEnvelope(request, CancellationToken.None);
    }

    /// <summary>
    ///     Voids (cancels) an envelope in created or in_progress status.
    ///     Recipients who have not signed yet are notified by email and their
    ///     signing links stop working; documents already signed by all
    ///     recipients are not affected. The optional reason is visible to
    ///     recipients. This action cannot be undone.
    /// </summary>
    /// <param name="request">Void envelope request payload. See <see cref="VoidEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public PdfGateEnvelope VoidEnvelope(
        VoidEnvelopeRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.VoidEnvelope(request.Id);
        var content = _httpClient.PostAsJson(url, BuildVoidEnvelopeBody(request),
            cts.Token);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Voids (cancels) an envelope in created or in_progress status.
    ///     Recipients who have not signed yet are notified by email and their
    ///     signing links stop working; documents already signed by all
    ///     recipients are not affected. The optional reason is visible to
    ///     recipients. This action cannot be undone.
    /// </summary>
    /// <param name="request">Void envelope request payload. See <see cref="VoidEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public async Task<PdfGateEnvelope> VoidEnvelopeAsync(
        VoidEnvelopeRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.VoidEnvelope(request.Id);
        var content = await _httpClient.PostAsJsonAsync(url,
            BuildVoidEnvelopeBody(request), cts.Token).ConfigureAwait(false);

        return _responseParser.ParseEnvelope(content, url);
    }

    private static string BuildVoidEnvelopeBody(VoidEnvelopeRequest request)
    {
        return request.Reason is null
            ? "{}"
            : JsonSerializer.Serialize(new { reason = request.Reason },
                JsonOptions);
    }

    /// <summary>
    ///     Permanently deletes an envelope and the files it produced.
    ///     The signed documents and audit logs are removed from storage,
    ///     recipient data is anonymized, and recipients lose access. Source
    ///     documents are not deleted. Only envelopes in draft, completed,
    ///     expired, or voided status can be deleted — void an active envelope
    ///     first. This action cannot be undone.
    /// </summary>
    /// <param name="request">Delete envelope request payload. See <see cref="DeleteEnvelopeRequest" />.</param>
    public void DeleteEnvelope(
        DeleteEnvelopeRequest request)
    {
        DeleteEnvelope(request, CancellationToken.None);
    }

    /// <summary>
    ///     Permanently deletes an envelope and the files it produced.
    ///     The signed documents and audit logs are removed from storage,
    ///     recipient data is anonymized, and recipients lose access. Source
    ///     documents are not deleted. Only envelopes in draft, completed,
    ///     expired, or voided status can be deleted — void an active envelope
    ///     first. This action cannot be undone.
    /// </summary>
    /// <param name="request">Delete envelope request payload. See <see cref="DeleteEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public void DeleteEnvelope(
        DeleteEnvelopeRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.DeleteEnvelope(request.Id);
        _httpClient.Delete(url, cts.Token);
    }

    /// <summary>
    ///     Permanently deletes an envelope and the files it produced.
    ///     The signed documents and audit logs are removed from storage,
    ///     recipient data is anonymized, and recipients lose access. Source
    ///     documents are not deleted. Only envelopes in draft, completed,
    ///     expired, or voided status can be deleted — void an active envelope
    ///     first. This action cannot be undone.
    /// </summary>
    /// <param name="request">Delete envelope request payload. See <see cref="DeleteEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task DeleteEnvelopeAsync(
        DeleteEnvelopeRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.DeleteEnvelope(request.Id);
        await _httpClient.DeleteAsync(url, cts.Token).ConfigureAwait(false);
    }

    /// <summary>
    ///     Creates an embed link for an embedded recipient to sign inside
    ///     your own application. The envelope must be in in_progress status.
    ///     The link expires after 10 minutes, so create it when the signer is
    ///     ready — one link per signing session. When the session ends the
    ///     iframe redirects to the returnUrl with event (signing_complete,
    ///     voided, expired or not_found), envelopeId, documentId and
    ///     recipientId appended as query parameters, preserving the
    ///     returnUrl's existing query parameters. On documents with a
    ///     signingOrder the link can only be created once it is the
    ///     recipient's turn (the API returns an error before that); the
    ///     envelope.recipient.activated webhook signals that moment.
    /// </summary>
    /// <param name="request">Create embed link request payload. See <see cref="CreateEmbedLinkRequest" />.</param>
    /// <returns>Embed link metadata response.</returns>
    public PdfGateEmbedLink CreateEmbedLink(
        CreateEmbedLinkRequest request)
    {
        return CreateEmbedLink(request, CancellationToken.None);
    }

    /// <summary>
    ///     Creates an embed link for an embedded recipient to sign inside
    ///     your own application. The envelope must be in in_progress status.
    ///     The link expires after 10 minutes, so create it when the signer is
    ///     ready — one link per signing session. When the session ends the
    ///     iframe redirects to the returnUrl with event (signing_complete,
    ///     voided, expired or not_found), envelopeId, documentId and
    ///     recipientId appended as query parameters, preserving the
    ///     returnUrl's existing query parameters. On documents with a
    ///     signingOrder the link can only be created once it is the
    ///     recipient's turn (the API returns an error before that); the
    ///     envelope.recipient.activated webhook signals that moment.
    /// </summary>
    /// <param name="request">Create embed link request payload. See <see cref="CreateEmbedLinkRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Embed link metadata response.</returns>
    public PdfGateEmbedLink CreateEmbedLink(
        CreateEmbedLinkRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateEmbedLink(request.Id);
        var content = _httpClient.PostAsJson(url,
            BuildCreateEmbedLinkBody(request), cts.Token);

        return _responseParser.Parse<PdfGateEmbedLink>(content, url,
            embedLink => !string.IsNullOrEmpty(embedLink.Url));
    }

    /// <summary>
    ///     Creates an embed link for an embedded recipient to sign inside
    ///     your own application. The envelope must be in in_progress status.
    ///     The link expires after 10 minutes, so create it when the signer is
    ///     ready — one link per signing session. When the session ends the
    ///     iframe redirects to the returnUrl with event (signing_complete,
    ///     voided, expired or not_found), envelopeId, documentId and
    ///     recipientId appended as query parameters, preserving the
    ///     returnUrl's existing query parameters. On documents with a
    ///     signingOrder the link can only be created once it is the
    ///     recipient's turn (the API returns an error before that); the
    ///     envelope.recipient.activated webhook signals that moment.
    /// </summary>
    /// <param name="request">Create embed link request payload. See <see cref="CreateEmbedLinkRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Embed link metadata response.</returns>
    public async Task<PdfGateEmbedLink> CreateEmbedLinkAsync(
        CreateEmbedLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateEmbedLink(request.Id);
        var content = await _httpClient.PostAsJsonAsync(url,
            BuildCreateEmbedLinkBody(request), cts.Token).ConfigureAwait(false);

        return _responseParser.Parse<PdfGateEmbedLink>(content, url,
            embedLink => !string.IsNullOrEmpty(embedLink.Url));
    }

    private static string BuildCreateEmbedLinkBody(
        CreateEmbedLinkRequest request)
    {
        return JsonSerializer.Serialize(new
        {
            documentId = request.DocumentId,
            recipientId = request.RecipientId,
            returnUrl = request.ReturnUrl
        }, JsonOptions);
    }

    /// <summary>
    ///     Replaces an envelope recipient who has not signed with another
    ///     recipient. The envelope must be in created or in_progress status.
    ///     A recipient who has signed a document cannot be changed on that
    ///     document. The new recipient is an existing recipient and must be
    ///     different from the one being replaced, so create a new person with
    ///     <see cref="CreateRecipient(CreateRecipientRequest)" /> first. The
    ///     new recipient keeps the role, fields and signing order of the
    ///     previous one. Without DocumentIds the change applies to every
    ///     document of the envelope that the recipient has not signed. The
    ///     change applies to all of the documents or to none. An embedded
    ///     recipient stays embedded. Embed links created before the change
    ///     stop working, so always create a new one with
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> and the
    ///     recipientId of the new recipient. Each changed document triggers
    ///     the envelope.recipient.changed webhook event.
    /// </summary>
    /// <param name="request">Change envelope recipient request payload. See <see cref="ChangeEnvelopeRecipientRequest" />.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public PdfGateEnvelope ChangeEnvelopeRecipient(
        ChangeEnvelopeRecipientRequest request)
    {
        return ChangeEnvelopeRecipient(request, CancellationToken.None);
    }

    /// <summary>
    ///     Replaces an envelope recipient who has not signed with another
    ///     recipient. The envelope must be in created or in_progress status.
    ///     A recipient who has signed a document cannot be changed on that
    ///     document. The new recipient is an existing recipient and must be
    ///     different from the one being replaced, so create a new person with
    ///     <see cref="CreateRecipient(CreateRecipientRequest)" /> first. The
    ///     new recipient keeps the role, fields and signing order of the
    ///     previous one. Without DocumentIds the change applies to every
    ///     document of the envelope that the recipient has not signed. The
    ///     change applies to all of the documents or to none. An embedded
    ///     recipient stays embedded. Embed links created before the change
    ///     stop working, so always create a new one with
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> and the
    ///     recipientId of the new recipient. Each changed document triggers
    ///     the envelope.recipient.changed webhook event.
    /// </summary>
    /// <param name="request">Change envelope recipient request payload. See <see cref="ChangeEnvelopeRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public PdfGateEnvelope ChangeEnvelopeRecipient(
        ChangeEnvelopeRecipientRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ChangeEnvelopeRecipient(request.Id);
        var content = _httpClient.PostAsJson(url,
            BuildChangeEnvelopeRecipientBody(request), cts.Token);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Replaces an envelope recipient who has not signed with another
    ///     recipient. The envelope must be in created or in_progress status.
    ///     A recipient who has signed a document cannot be changed on that
    ///     document. The new recipient is an existing recipient and must be
    ///     different from the one being replaced, so create a new person with
    ///     <see cref="CreateRecipient(CreateRecipientRequest)" /> first. The
    ///     new recipient keeps the role, fields and signing order of the
    ///     previous one. Without DocumentIds the change applies to every
    ///     document of the envelope that the recipient has not signed. The
    ///     change applies to all of the documents or to none. An embedded
    ///     recipient stays embedded. Embed links created before the change
    ///     stop working, so always create a new one with
    ///     <see cref="CreateEmbedLink(CreateEmbedLinkRequest)" /> and the
    ///     recipientId of the new recipient. Each changed document triggers
    ///     the envelope.recipient.changed webhook event.
    /// </summary>
    /// <param name="request">Change envelope recipient request payload. See <see cref="ChangeEnvelopeRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated envelope metadata response.</returns>
    public async Task<PdfGateEnvelope> ChangeEnvelopeRecipientAsync(
        ChangeEnvelopeRecipientRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ChangeEnvelopeRecipient(request.Id);
        var content = await _httpClient.PostAsJsonAsync(url,
                BuildChangeEnvelopeRecipientBody(request), cts.Token)
            .ConfigureAwait(false);

        return _responseParser.ParseEnvelope(content, url);
    }

    private static string BuildChangeEnvelopeRecipientBody(
        ChangeEnvelopeRecipientRequest request)
    {
        // JsonOptions ignores null values, so documentIds is left out of the
        // body when it is not given.
        return JsonSerializer.Serialize(new
        {
            recipientId = request.RecipientId,
            documentIds = request.DocumentIds,
            newRecipientId = request.NewRecipientId
        }, JsonOptions);
    }

    /// <summary>
    ///     Permanently delete a stored document.
    ///     A document referenced by a draft or in-progress envelope cannot be
    ///     deleted until those envelopes are completed or expired.
    /// </summary>
    /// <param name="request">Delete document request payload. See <see cref="DeleteDocumentRequest" />.</param>
    public void DeleteDocument(
        DeleteDocumentRequest request)
    {
        DeleteDocument(request, CancellationToken.None);
    }

    /// <summary>
    ///     Permanently delete a stored document.
    ///     A document referenced by a draft or in-progress envelope cannot be
    ///     deleted until those envelopes are completed or expired.
    /// </summary>
    /// <param name="request">Delete document request payload. See <see cref="DeleteDocumentRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public void DeleteDocument(
        DeleteDocumentRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.DeleteDocument(request.DocumentId);
        _httpClient.Delete(url, cts.Token);
    }

    /// <summary>
    ///     Permanently delete a stored document.
    ///     A document referenced by a draft or in-progress envelope cannot be
    ///     deleted until those envelopes are completed or expired.
    /// </summary>
    /// <param name="request">Delete document request payload. See <see cref="DeleteDocumentRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task DeleteDocumentAsync(
        DeleteDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.DeleteDocument(request.DocumentId);
        await _httpClient.DeleteAsync(url, cts.Token).ConfigureAwait(false);
    }

    /// <summary>
    ///     Creates a stored recipient that can be reused across envelopes via
    ///     its recipientId. The email is stored lowercased and cannot be
    ///     changed after creation. Emails are not unique: every call creates
    ///     a new recipient.
    /// </summary>
    /// <param name="request">Create recipient request payload. See <see cref="CreateRecipientRequest" />.</param>
    /// <returns>Created recipient metadata response.</returns>
    public PdfGateRecipient CreateRecipient(
        CreateRecipientRequest request)
    {
        return CreateRecipient(request, CancellationToken.None);
    }

    /// <summary>
    ///     Creates a stored recipient that can be reused across envelopes via
    ///     its recipientId. The email is stored lowercased and cannot be
    ///     changed after creation. Emails are not unique: every call creates
    ///     a new recipient.
    /// </summary>
    /// <param name="request">Create recipient request payload. See <see cref="CreateRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created recipient metadata response.</returns>
    public PdfGateRecipient CreateRecipient(
        CreateRecipientRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateRecipient;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Creates a stored recipient that can be reused across envelopes via
    ///     its recipientId. The email is stored lowercased and cannot be
    ///     changed after creation. Emails are not unique: every call creates
    ///     a new recipient.
    /// </summary>
    /// <param name="request">Create recipient request payload. See <see cref="CreateRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created recipient metadata response.</returns>
    public async Task<PdfGateRecipient> CreateRecipientAsync(
        CreateRecipientRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateRecipient;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Lists stored recipients with the given email address, oldest
    ///     first. The lookup is case-insensitive.
    /// </summary>
    /// <param name="request">List recipients request payload. See <see cref="ListRecipientsRequest" />.</param>
    /// <returns>List of stored recipients matching the email.</returns>
    public PdfGateRecipientList ListRecipients(
        ListRecipientsRequest request)
    {
        return ListRecipients(request, CancellationToken.None);
    }

    /// <summary>
    ///     Lists stored recipients with the given email address, oldest
    ///     first. The lookup is case-insensitive.
    /// </summary>
    /// <param name="request">List recipients request payload. See <see cref="ListRecipientsRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of stored recipients matching the email.</returns>
    public PdfGateRecipientList ListRecipients(
        ListRecipientsRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ListRecipients(request.Email);
        var content = _httpClient.Get(url, cts.Token);

        return _responseParser.Parse<PdfGateRecipientList>(content, url);
    }

    /// <summary>
    ///     Lists stored recipients with the given email address, oldest
    ///     first. The lookup is case-insensitive.
    /// </summary>
    /// <param name="request">List recipients request payload. See <see cref="ListRecipientsRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of stored recipients matching the email.</returns>
    public async Task<PdfGateRecipientList> ListRecipientsAsync(
        ListRecipientsRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ListRecipients(request.Email);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return _responseParser.Parse<PdfGateRecipientList>(content, url);
    }

    /// <summary>
    ///     Gets a stored recipient by its identifier.
    /// </summary>
    /// <param name="request">Get recipient request payload. See <see cref="GetRecipientRequest" />.</param>
    /// <returns>Stored recipient metadata response.</returns>
    public PdfGateRecipient GetRecipient(
        GetRecipientRequest request)
    {
        return GetRecipient(request, CancellationToken.None);
    }

    /// <summary>
    ///     Gets a stored recipient by its identifier.
    /// </summary>
    /// <param name="request">Get recipient request payload. See <see cref="GetRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Stored recipient metadata response.</returns>
    public PdfGateRecipient GetRecipient(
        GetRecipientRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetRecipient(request.Id);
        var content = _httpClient.Get(url, cts.Token);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Gets a stored recipient by its identifier.
    /// </summary>
    /// <param name="request">Get recipient request payload. See <see cref="GetRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Stored recipient metadata response.</returns>
    public async Task<PdfGateRecipient> GetRecipientAsync(
        GetRecipientRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetRecipient(request.Id);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Updates a stored recipient's name and/or metadata. The email
    ///     address cannot be changed. Existing envelopes are not affected:
    ///     they keep the recipient name they were created with.
    /// </summary>
    /// <param name="request">Update recipient request payload. See <see cref="UpdateRecipientRequest" />.</param>
    /// <returns>Updated recipient metadata response.</returns>
    public PdfGateRecipient UpdateRecipient(
        UpdateRecipientRequest request)
    {
        return UpdateRecipient(request, CancellationToken.None);
    }

    /// <summary>
    ///     Updates a stored recipient's name and/or metadata. The email
    ///     address cannot be changed. Existing envelopes are not affected:
    ///     they keep the recipient name they were created with.
    /// </summary>
    /// <param name="request">Update recipient request payload. See <see cref="UpdateRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated recipient metadata response.</returns>
    public PdfGateRecipient UpdateRecipient(
        UpdateRecipientRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetRecipient(request.Id);
        var content = _httpClient.PatchAsJson(url,
            BuildUpdateRecipientBody(request), cts.Token);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Updates a stored recipient's name and/or metadata. The email
    ///     address cannot be changed. Existing envelopes are not affected:
    ///     they keep the recipient name they were created with.
    /// </summary>
    /// <param name="request">Update recipient request payload. See <see cref="UpdateRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated recipient metadata response.</returns>
    public async Task<PdfGateRecipient> UpdateRecipientAsync(
        UpdateRecipientRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetRecipient(request.Id);
        var content = await _httpClient.PatchAsJsonAsync(url,
            BuildUpdateRecipientBody(request), cts.Token).ConfigureAwait(false);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Deletes a stored recipient. The record is kept with its personal
    ///     data removed, so later reads return 404 and a new envelope to the
    ///     same address creates a fresh recipient. Envelopes already sent
    ///     are not affected. A recipient with an active stored signature or
    ///     a pending enrolment cannot be deleted: call
    ///     <see cref="RemoveRecipientSignature(RemoveRecipientSignatureRequest)" />
    ///     first.
    /// </summary>
    /// <param name="request">Delete recipient request payload. See <see cref="DeleteRecipientRequest" />.</param>
    public void DeleteRecipient(
        DeleteRecipientRequest request)
    {
        DeleteRecipient(request, CancellationToken.None);
    }

    /// <summary>
    ///     Deletes a stored recipient. The record is kept with its personal
    ///     data removed, so later reads return 404 and a new envelope to the
    ///     same address creates a fresh recipient. Envelopes already sent
    ///     are not affected. A recipient with an active stored signature or
    ///     a pending enrolment cannot be deleted: call
    ///     <see cref="RemoveRecipientSignature(RemoveRecipientSignatureRequest)" />
    ///     first.
    /// </summary>
    /// <param name="request">Delete recipient request payload. See <see cref="DeleteRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public void DeleteRecipient(
        DeleteRecipientRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.DeleteRecipient(request.Id);
        _httpClient.Delete(url, cts.Token);
    }

    /// <summary>
    ///     Deletes a stored recipient. The record is kept with its personal
    ///     data removed, so later reads return 404 and a new envelope to the
    ///     same address creates a fresh recipient. Envelopes already sent
    ///     are not affected. A recipient with an active stored signature or
    ///     a pending enrolment cannot be deleted: call
    ///     <see cref="RemoveRecipientSignatureAsync(RemoveRecipientSignatureRequest, CancellationToken)" />
    ///     first.
    /// </summary>
    /// <param name="request">Delete recipient request payload. See <see cref="DeleteRecipientRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task DeleteRecipientAsync(
        DeleteRecipientRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.DeleteRecipient(request.Id);
        await _httpClient.DeleteAsync(url, cts.Token).ConfigureAwait(false);
    }

    /// <summary>
    ///     Automatic signing: emails the recipient a link to store a
    ///     reusable signature. The recipient verifies their email with a
    ///     one-time code, accepts the authorization text and types, draws or
    ///     uploads their signature. The link is valid for 7 days; calling
    ///     this again replaces a pending request. Once the enrolment is
    ///     complete the recipient.signature.enrolled webhook fires and
    ///     envelopes can set autoSign on this recipient. Rejected when the
    ///     recipient has no email or already has an active stored signature.
    /// </summary>
    /// <param name="request">Request recipient signature request payload. See <see cref="RequestRecipientSignatureRequest" />.</param>
    /// <returns>Recipient metadata response with the signature status set to pending.</returns>
    public PdfGateRecipient RequestRecipientSignature(
        RequestRecipientSignatureRequest request)
    {
        return RequestRecipientSignature(request, CancellationToken.None);
    }

    /// <summary>
    ///     Automatic signing: emails the recipient a link to store a
    ///     reusable signature. The recipient verifies their email with a
    ///     one-time code, accepts the authorization text and types, draws or
    ///     uploads their signature. The link is valid for 7 days; calling
    ///     this again replaces a pending request. Once the enrolment is
    ///     complete the recipient.signature.enrolled webhook fires and
    ///     envelopes can set autoSign on this recipient. Rejected when the
    ///     recipient has no email or already has an active stored signature.
    /// </summary>
    /// <param name="request">Request recipient signature request payload. See <see cref="RequestRecipientSignatureRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Recipient metadata response with the signature status set to pending.</returns>
    public PdfGateRecipient RequestRecipientSignature(
        RequestRecipientSignatureRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.RequestRecipientSignature(request.Id);
        var content = _httpClient.PostAsJson(url, "{}", cts.Token);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Automatic signing: emails the recipient a link to store a
    ///     reusable signature. The recipient verifies their email with a
    ///     one-time code, accepts the authorization text and types, draws or
    ///     uploads their signature. The link is valid for 7 days; calling
    ///     this again replaces a pending request. Once the enrolment is
    ///     complete the recipient.signature.enrolled webhook fires and
    ///     envelopes can set autoSign on this recipient. Rejected when the
    ///     recipient has no email or already has an active stored signature.
    /// </summary>
    /// <param name="request">Request recipient signature request payload. See <see cref="RequestRecipientSignatureRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Recipient metadata response with the signature status set to pending.</returns>
    public async Task<PdfGateRecipient> RequestRecipientSignatureAsync(
        RequestRecipientSignatureRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.RequestRecipientSignature(request.Id);
        var content = await _httpClient.PostAsJsonAsync(url, "{}", cts.Token)
            .ConfigureAwait(false);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Automatic signing: removes the stored signature of a recipient, or
    ///     cancels a pending enrolment. Envelopes already waiting on an
    ///     automatic signature fall back to a signing link emailed to the
    ///     recipient. Removing an active signature fires the
    ///     recipient.signature.revoked webhook. Idempotent: a recipient
    ///     without a stored signature is returned unchanged.
    /// </summary>
    /// <param name="request">Remove recipient signature request payload. See <see cref="RemoveRecipientSignatureRequest" />.</param>
    /// <returns>Recipient metadata response.</returns>
    public PdfGateRecipient RemoveRecipientSignature(
        RemoveRecipientSignatureRequest request)
    {
        return RemoveRecipientSignature(request, CancellationToken.None);
    }

    /// <summary>
    ///     Automatic signing: removes the stored signature of a recipient, or
    ///     cancels a pending enrolment. Envelopes already waiting on an
    ///     automatic signature fall back to a signing link emailed to the
    ///     recipient. Removing an active signature fires the
    ///     recipient.signature.revoked webhook. Idempotent: a recipient
    ///     without a stored signature is returned unchanged.
    /// </summary>
    /// <param name="request">Remove recipient signature request payload. See <see cref="RemoveRecipientSignatureRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Recipient metadata response.</returns>
    public PdfGateRecipient RemoveRecipientSignature(
        RemoveRecipientSignatureRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.RemoveRecipientSignature(request.Id);
        var content = _httpClient.Delete(url, cts.Token);

        return ParseRecipient(content, url);
    }

    /// <summary>
    ///     Automatic signing: removes the stored signature of a recipient, or
    ///     cancels a pending enrolment. Envelopes already waiting on an
    ///     automatic signature fall back to a signing link emailed to the
    ///     recipient. Removing an active signature fires the
    ///     recipient.signature.revoked webhook. Idempotent: a recipient
    ///     without a stored signature is returned unchanged.
    /// </summary>
    /// <param name="request">Remove recipient signature request payload. See <see cref="RemoveRecipientSignatureRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Recipient metadata response.</returns>
    public async Task<PdfGateRecipient> RemoveRecipientSignatureAsync(
        RemoveRecipientSignatureRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.RemoveRecipientSignature(request.Id);
        var content = await _httpClient.DeleteAsync(url, cts.Token)
            .ConfigureAwait(false);

        return ParseRecipient(content, url);
    }

    private static string BuildUpdateRecipientBody(
        UpdateRecipientRequest request)
    {
        return JsonSerializer.Serialize(new
        {
            name = request.Name,
            metadata = request.Metadata
        }, JsonOptions);
    }

    private PdfGateRecipient ParseRecipient(string content, string url)
    {
        return _responseParser.Parse<PdfGateRecipient>(content, url,
            recipient => !string.IsNullOrEmpty(recipient.Id));
    }

    /// <summary>
    ///     Creates a branding from a logo and an optional colour. An envelope
    ///     with a branding shows them in its signing emails, on its signing page
    ///     and in its audit log, in place of the PDFGate logo and colours. The
    ///     logo must be a PNG or JPG file of 200 KB or less, with a width and a
    ///     height of up to 2000 pixels each. The default branding is used for
    ///     every envelope created without a branding id. The stream of the logo
    ///     is owned by the caller so it must be disposed by the caller.
    /// </summary>
    /// <param name="request">Create branding request payload. See <see cref="CreateBrandingRequest" />.</param>
    /// <returns>Created branding metadata response.</returns>
    public PdfGateBranding CreateBranding(
        CreateBrandingRequest request)
    {
        return CreateBranding(request, CancellationToken.None);
    }

    /// <summary>
    ///     Creates a branding from a logo and an optional colour. An envelope
    ///     with a branding shows them in its signing emails, on its signing page
    ///     and in its audit log, in place of the PDFGate logo and colours. The
    ///     logo must be a PNG or JPG file of 200 KB or less, with a width and a
    ///     height of up to 2000 pixels each. The default branding is used for
    ///     every envelope created without a branding id. The stream of the logo
    ///     is owned by the caller so it must be disposed by the caller.
    /// </summary>
    /// <param name="request">Create branding request payload. See <see cref="CreateBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created branding metadata response.</returns>
    public PdfGateBranding CreateBranding(
        CreateBrandingRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);
        Guard.ThrowIfNull(request.Logo);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateBranding;
        MultipartFormDataContent form = BuildCreateBrandingForm(request);
        var content = _httpClient.PostAsMultipart(url, form, cts.Token);

        return ParseBranding(content, url);
    }

    /// <summary>
    ///     Creates a branding from a logo and an optional colour. An envelope
    ///     with a branding shows them in its signing emails, on its signing page
    ///     and in its audit log, in place of the PDFGate logo and colours. The
    ///     logo must be a PNG or JPG file of 200 KB or less, with a width and a
    ///     height of up to 2000 pixels each. The default branding is used for
    ///     every envelope created without a branding id. The stream of the logo
    ///     is owned by the caller so it must be disposed by the caller.
    /// </summary>
    /// <param name="request">Create branding request payload. See <see cref="CreateBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created branding metadata response.</returns>
    public async Task<PdfGateBranding> CreateBrandingAsync(
        CreateBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);
        Guard.ThrowIfNull(request.Logo);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateBranding;
        MultipartFormDataContent form = BuildCreateBrandingForm(request);
        var content = await _httpClient.PostAsMultipartAsync(url, form,
            cts.Token).ConfigureAwait(false);

        return ParseBranding(content, url);
    }

    /// <summary>
    ///     Lists the brandings of the account, newest first.
    /// </summary>
    /// <returns>List of the brandings of the account.</returns>
    public PdfGateBrandingList ListBrandings()
    {
        return ListBrandings(CancellationToken.None);
    }

    /// <summary>
    ///     Lists the brandings of the account, newest first.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of the brandings of the account.</returns>
    public PdfGateBrandingList ListBrandings(
        CancellationToken cancellationToken)
    {
        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ListBrandings;
        var content = _httpClient.Get(url, cts.Token);

        return _responseParser.Parse<PdfGateBrandingList>(content, url);
    }

    /// <summary>
    ///     Lists the brandings of the account, newest first.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of the brandings of the account.</returns>
    public async Task<PdfGateBrandingList> ListBrandingsAsync(
        CancellationToken cancellationToken = default)
    {
        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ListBrandings;
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return _responseParser.Parse<PdfGateBrandingList>(content, url);
    }

    /// <summary>
    ///     Gets a branding by its identifier.
    /// </summary>
    /// <param name="request">Get branding request payload. See <see cref="GetBrandingRequest" />.</param>
    /// <returns>Branding metadata response.</returns>
    public PdfGateBranding GetBranding(
        GetBrandingRequest request)
    {
        return GetBranding(request, CancellationToken.None);
    }

    /// <summary>
    ///     Gets a branding by its identifier.
    /// </summary>
    /// <param name="request">Get branding request payload. See <see cref="GetBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Branding metadata response.</returns>
    public PdfGateBranding GetBranding(
        GetBrandingRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetBranding(request.Id);
        var content = _httpClient.Get(url, cts.Token);

        return ParseBranding(content, url);
    }

    /// <summary>
    ///     Gets a branding by its identifier.
    /// </summary>
    /// <param name="request">Get branding request payload. See <see cref="GetBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Branding metadata response.</returns>
    public async Task<PdfGateBranding> GetBrandingAsync(
        GetBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetBranding(request.Id);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return ParseBranding(content, url);
    }

    /// <summary>
    ///     Updates a branding. Only the properties that are set change. Set a
    ///     new logo to replace the image, and set the colour to an empty string
    ///     to remove it. A change applies to every envelope that uses the
    ///     branding, including envelopes that were already sent. The URL of a
    ///     replaced logo keeps working. Its ending follows the file type, so it
    ///     changes when a PNG is replaced with a JPG. The new image can take up
    ///     to 10 minutes to appear. The stream of a new logo is owned by the
    ///     caller so it must be disposed by the caller.
    /// </summary>
    /// <param name="request">Update branding request payload. See <see cref="UpdateBrandingRequest" />.</param>
    /// <returns>Updated branding metadata response.</returns>
    public PdfGateBranding UpdateBranding(
        UpdateBrandingRequest request)
    {
        return UpdateBranding(request, CancellationToken.None);
    }

    /// <summary>
    ///     Updates a branding. Only the properties that are set change. Set a
    ///     new logo to replace the image, and set the colour to an empty string
    ///     to remove it. A change applies to every envelope that uses the
    ///     branding, including envelopes that were already sent. The URL of a
    ///     replaced logo keeps working. Its ending follows the file type, so it
    ///     changes when a PNG is replaced with a JPG. The new image can take up
    ///     to 10 minutes to appear. The stream of a new logo is owned by the
    ///     caller so it must be disposed by the caller.
    /// </summary>
    /// <param name="request">Update branding request payload. See <see cref="UpdateBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated branding metadata response.</returns>
    public PdfGateBranding UpdateBranding(
        UpdateBrandingRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetBranding(request.Id);
        var content = request.Logo is null
            ? _httpClient.PatchAsJson(url, BuildUpdateBrandingBody(request),
                cts.Token)
            : _httpClient.PatchAsMultipart(url,
                BuildUpdateBrandingForm(request), cts.Token);

        return ParseBranding(content, url);
    }

    /// <summary>
    ///     Updates a branding. Only the properties that are set change. Set a
    ///     new logo to replace the image, and set the colour to an empty string
    ///     to remove it. A change applies to every envelope that uses the
    ///     branding, including envelopes that were already sent. The URL of a
    ///     replaced logo keeps working. Its ending follows the file type, so it
    ///     changes when a PNG is replaced with a JPG. The new image can take up
    ///     to 10 minutes to appear. The stream of a new logo is owned by the
    ///     caller so it must be disposed by the caller.
    /// </summary>
    /// <param name="request">Update branding request payload. See <see cref="UpdateBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated branding metadata response.</returns>
    public async Task<PdfGateBranding> UpdateBrandingAsync(
        UpdateBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetBranding(request.Id);
        var content = request.Logo is null
            ? await _httpClient.PatchAsJsonAsync(url,
                    BuildUpdateBrandingBody(request), cts.Token)
                .ConfigureAwait(false)
            : await _httpClient.PatchAsMultipartAsync(url,
                    BuildUpdateBrandingForm(request), cts.Token)
                .ConfigureAwait(false);

        return ParseBranding(content, url);
    }

    /// <summary>
    ///     Deletes a branding. Envelopes that use it show the PDFGate logo and
    ///     colours again.
    /// </summary>
    /// <param name="request">Delete branding request payload. See <see cref="DeleteBrandingRequest" />.</param>
    public void DeleteBranding(
        DeleteBrandingRequest request)
    {
        DeleteBranding(request, CancellationToken.None);
    }

    /// <summary>
    ///     Deletes a branding. Envelopes that use it show the PDFGate logo and
    ///     colours again.
    /// </summary>
    /// <param name="request">Delete branding request payload. See <see cref="DeleteBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public void DeleteBranding(
        DeleteBrandingRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetBranding(request.Id);
        _httpClient.Delete(url, cts.Token);
    }

    /// <summary>
    ///     Deletes a branding. Envelopes that use it show the PDFGate logo and
    ///     colours again.
    /// </summary>
    /// <param name="request">Delete branding request payload. See <see cref="DeleteBrandingRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task DeleteBrandingAsync(
        DeleteBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetBranding(request.Id);
        await _httpClient.DeleteAsync(url, cts.Token).ConfigureAwait(false);
    }

    private static MultipartFormDataContent BuildCreateBrandingForm(
        CreateBrandingRequest request)
    {
        return new BrandingMultipartRequestBuilder(request.Logo,
            request.Name, request.PrimaryColor, request.IsDefault,
            request.Metadata, JsonOptions).Build();
    }

    private static MultipartFormDataContent BuildUpdateBrandingForm(
        UpdateBrandingRequest request)
    {
        return new BrandingMultipartRequestBuilder(request.Logo!,
            request.Name, request.PrimaryColor, request.IsDefault,
            request.Metadata, JsonOptions).Build();
    }

    private static string BuildUpdateBrandingBody(
        UpdateBrandingRequest request)
    {
        // JsonOptions ignores null values, so only the properties that are
        // set are sent. An empty primaryColor is kept: it removes the colour.
        return JsonSerializer.Serialize(new
        {
            name = request.Name,
            primaryColor = request.PrimaryColor,
            isDefault = request.IsDefault,
            metadata = request.Metadata
        }, JsonOptions);
    }

    private PdfGateBranding ParseBranding(string content, string url)
    {
        return _responseParser.Parse<PdfGateBranding>(content, url,
            branding => !string.IsNullOrEmpty(branding.Id));
    }

    /// <summary>
    ///     Creates a signing template from stored documents with fillable fields.
    ///     A signing template holds one or more documents with their fields and
    ///     roles, and is sent for signing more than once. The template gets its own
    ///     copy of each source document, so a later change or deletion of a source
    ///     document does not change the template. The roles of a template document
    ///     come from the role of its fields. A document whose fields have no role
    ///     gets one role named <c>Recipient 1</c>.
    /// </summary>
    /// <param name="request">Create signing template request payload. See <see cref="CreateSigningTemplateRequest" />.</param>
    /// <returns>Created signing template metadata response.</returns>
    public PdfGateSigningTemplate CreateSigningTemplate(
        CreateSigningTemplateRequest request)
    {
        return CreateSigningTemplate(request, CancellationToken.None);
    }

    /// <summary>
    ///     Creates a signing template from stored documents with fillable fields.
    ///     A signing template holds one or more documents with their fields and
    ///     roles, and is sent for signing more than once. The template gets its own
    ///     copy of each source document, so a later change or deletion of a source
    ///     document does not change the template. The roles of a template document
    ///     come from the role of its fields. A document whose fields have no role
    ///     gets one role named <c>Recipient 1</c>.
    /// </summary>
    /// <param name="request">Create signing template request payload. See <see cref="CreateSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created signing template metadata response.</returns>
    public PdfGateSigningTemplate CreateSigningTemplate(
        CreateSigningTemplateRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateSigningTemplate;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return ParseSigningTemplate(content, url);
    }

    /// <summary>
    ///     Creates a signing template from stored documents with fillable fields.
    ///     A signing template holds one or more documents with their fields and
    ///     roles, and is sent for signing more than once. The template gets its own
    ///     copy of each source document, so a later change or deletion of a source
    ///     document does not change the template. The roles of a template document
    ///     come from the role of its fields. A document whose fields have no role
    ///     gets one role named <c>Recipient 1</c>.
    /// </summary>
    /// <param name="request">Create signing template request payload. See <see cref="CreateSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created signing template metadata response.</returns>
    public async Task<PdfGateSigningTemplate> CreateSigningTemplateAsync(
        CreateSigningTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateSigningTemplate;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return ParseSigningTemplate(content, url);
    }

    /// <summary>
    ///     Lists the signing templates of the account, newest first. Signing
    ///     templates built in the dashboard are returned too.
    /// </summary>
    /// <returns>Signing templates of the page and the pagination.</returns>
    public PdfGateSigningTemplateList ListSigningTemplates()
    {
        return ListSigningTemplates(CancellationToken.None);
    }

    /// <summary>
    ///     Lists the signing templates of the account, newest first. Signing
    ///     templates built in the dashboard are returned too.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signing templates of the page and the pagination.</returns>
    public PdfGateSigningTemplateList ListSigningTemplates(
        CancellationToken cancellationToken)
    {
        return ListSigningTemplates(new ListSigningTemplatesRequest(),
            cancellationToken);
    }

    /// <summary>
    ///     Lists the signing templates of the account, newest first. Signing
    ///     templates built in the dashboard are returned too.
    /// </summary>
    /// <param name="request">List signing templates request payload. See <see cref="ListSigningTemplatesRequest" />.</param>
    /// <returns>Signing templates of the page and the pagination.</returns>
    public PdfGateSigningTemplateList ListSigningTemplates(
        ListSigningTemplatesRequest request)
    {
        return ListSigningTemplates(request, CancellationToken.None);
    }

    /// <summary>
    ///     Lists the signing templates of the account, newest first. Signing
    ///     templates built in the dashboard are returned too.
    /// </summary>
    /// <param name="request">List signing templates request payload. See <see cref="ListSigningTemplatesRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signing templates of the page and the pagination.</returns>
    public PdfGateSigningTemplateList ListSigningTemplates(
        ListSigningTemplatesRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ListSigningTemplates(request.Page,
            request.Limit);
        var content = _httpClient.Get(url, cts.Token);

        return _responseParser.Parse<PdfGateSigningTemplateList>(content,
            url);
    }

    /// <summary>
    ///     Lists the signing templates of the account, newest first. Signing
    ///     templates built in the dashboard are returned too.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signing templates of the page and the pagination.</returns>
    public Task<PdfGateSigningTemplateList> ListSigningTemplatesAsync(
        CancellationToken cancellationToken = default)
    {
        return ListSigningTemplatesAsync(new ListSigningTemplatesRequest(),
            cancellationToken);
    }

    /// <summary>
    ///     Lists the signing templates of the account, newest first. Signing
    ///     templates built in the dashboard are returned too.
    /// </summary>
    /// <param name="request">List signing templates request payload. See <see cref="ListSigningTemplatesRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signing templates of the page and the pagination.</returns>
    public async Task<PdfGateSigningTemplateList> ListSigningTemplatesAsync(
        ListSigningTemplatesRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.ListSigningTemplates(request.Page,
            request.Limit);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return _responseParser.Parse<PdfGateSigningTemplateList>(content,
            url);
    }

    /// <summary>
    ///     Gets a signing template by its identifier, with its documents, the roles
    ///     of each document and the fields of each role.
    /// </summary>
    /// <param name="request">Get signing template request payload. See <see cref="GetSigningTemplateRequest" />.</param>
    /// <returns>Signing template metadata response.</returns>
    public PdfGateSigningTemplate GetSigningTemplate(
        GetSigningTemplateRequest request)
    {
        return GetSigningTemplate(request, CancellationToken.None);
    }

    /// <summary>
    ///     Gets a signing template by its identifier, with its documents, the roles
    ///     of each document and the fields of each role.
    /// </summary>
    /// <param name="request">Get signing template request payload. See <see cref="GetSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signing template metadata response.</returns>
    public PdfGateSigningTemplate GetSigningTemplate(
        GetSigningTemplateRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetSigningTemplate(request.Id);
        var content = _httpClient.Get(url, cts.Token);

        return ParseSigningTemplate(content, url);
    }

    /// <summary>
    ///     Gets a signing template by its identifier, with its documents, the roles
    ///     of each document and the fields of each role.
    /// </summary>
    /// <param name="request">Get signing template request payload. See <see cref="GetSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signing template metadata response.</returns>
    public async Task<PdfGateSigningTemplate> GetSigningTemplateAsync(
        GetSigningTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetSigningTemplate(request.Id);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return ParseSigningTemplate(content, url);
    }

    /// <summary>
    ///     Updates a signing template. Only the properties that are set change, and
    ///     at least one of the name, the metadata and the documents is needed. The
    ///     metadata replaces the stored metadata as a whole. The documents replace
    ///     every document of the template with new copies, and each new document
    ///     gets a new document id. Envelopes created before the update keep their
    ///     own documents and their template version.
    /// </summary>
    /// <param name="request">Update signing template request payload. See <see cref="UpdateSigningTemplateRequest" />.</param>
    /// <returns>Updated signing template metadata response.</returns>
    public PdfGateSigningTemplate UpdateSigningTemplate(
        UpdateSigningTemplateRequest request)
    {
        return UpdateSigningTemplate(request, CancellationToken.None);
    }

    /// <summary>
    ///     Updates a signing template. Only the properties that are set change, and
    ///     at least one of the name, the metadata and the documents is needed. The
    ///     metadata replaces the stored metadata as a whole. The documents replace
    ///     every document of the template with new copies, and each new document
    ///     gets a new document id. Envelopes created before the update keep their
    ///     own documents and their template version.
    /// </summary>
    /// <param name="request">Update signing template request payload. See <see cref="UpdateSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated signing template metadata response.</returns>
    public PdfGateSigningTemplate UpdateSigningTemplate(
        UpdateSigningTemplateRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetSigningTemplate(request.Id);
        var content = _httpClient.PatchAsJson(url,
            BuildUpdateSigningTemplateBody(request), cts.Token);

        return ParseSigningTemplate(content, url);
    }

    /// <summary>
    ///     Updates a signing template. Only the properties that are set change, and
    ///     at least one of the name, the metadata and the documents is needed. The
    ///     metadata replaces the stored metadata as a whole. The documents replace
    ///     every document of the template with new copies, and each new document
    ///     gets a new document id. Envelopes created before the update keep their
    ///     own documents and their template version.
    /// </summary>
    /// <param name="request">Update signing template request payload. See <see cref="UpdateSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated signing template metadata response.</returns>
    public async Task<PdfGateSigningTemplate> UpdateSigningTemplateAsync(
        UpdateSigningTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetSigningTemplate(request.Id);
        var content = await _httpClient.PatchAsJsonAsync(url,
                BuildUpdateSigningTemplateBody(request), cts.Token)
            .ConfigureAwait(false);

        return ParseSigningTemplate(content, url);
    }

    /// <summary>
    ///     Deletes a signing template and the files of its documents. Envelopes
    ///     created from the template are not affected. Each one has its own copy of
    ///     the documents and keeps the identifier and the version of the template.
    /// </summary>
    /// <param name="request">Delete signing template request payload. See <see cref="DeleteSigningTemplateRequest" />.</param>
    public void DeleteSigningTemplate(
        DeleteSigningTemplateRequest request)
    {
        DeleteSigningTemplate(request, CancellationToken.None);
    }

    /// <summary>
    ///     Deletes a signing template and the files of its documents. Envelopes
    ///     created from the template are not affected. Each one has its own copy of
    ///     the documents and keeps the identifier and the version of the template.
    /// </summary>
    /// <param name="request">Delete signing template request payload. See <see cref="DeleteSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public void DeleteSigningTemplate(
        DeleteSigningTemplateRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetSigningTemplate(request.Id);
        _httpClient.Delete(url, cts.Token);
    }

    /// <summary>
    ///     Deletes a signing template and the files of its documents. Envelopes
    ///     created from the template are not affected. Each one has its own copy of
    ///     the documents and keeps the identifier and the version of the template.
    /// </summary>
    /// <param name="request">Delete signing template request payload. See <see cref="DeleteSigningTemplateRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task DeleteSigningTemplateAsync(
        DeleteSigningTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetSigningTemplate(request.Id);
        await _httpClient.DeleteAsync(url, cts.Token).ConfigureAwait(false);
    }

    /// <summary>
    ///     Creates an envelope from a signing template. The request takes the
    ///     properties of <see cref="CreateEnvelopeRequest" /> with one difference. A
    ///     document is named with the document id it has in the template, in place
    ///     of a source document id. The request must include every document of the
    ///     template, each one once. Every recipient needs a role of that document,
    ///     and every role needs exactly one recipient. The envelope gets its own
    ///     copy of every document and is created in the created status, so it is
    ///     sent with <see cref="SendEnvelope(SendEnvelopeRequest)" />. The returned
    ///     envelope carries the identifier of the template and the version it had
    ///     when the envelope was created.
    /// </summary>
    /// <param name="request">Create envelope from signing template request payload. See <see cref="CreateSigningTemplateEnvelopeRequest" />.</param>
    /// <returns>Created envelope metadata response.</returns>
    public PdfGateEnvelope CreateSigningTemplateEnvelope(
        CreateSigningTemplateEnvelopeRequest request)
    {
        return CreateSigningTemplateEnvelope(request, CancellationToken.None);
    }

    /// <summary>
    ///     Creates an envelope from a signing template. The request takes the
    ///     properties of <see cref="CreateEnvelopeRequest" /> with one difference. A
    ///     document is named with the document id it has in the template, in place
    ///     of a source document id. The request must include every document of the
    ///     template, each one once. Every recipient needs a role of that document,
    ///     and every role needs exactly one recipient. The envelope gets its own
    ///     copy of every document and is created in the created status, so it is
    ///     sent with <see cref="SendEnvelope(SendEnvelopeRequest)" />. The returned
    ///     envelope carries the identifier of the template and the version it had
    ///     when the envelope was created.
    /// </summary>
    /// <param name="request">Create envelope from signing template request payload. See <see cref="CreateSigningTemplateEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created envelope metadata response.</returns>
    public PdfGateEnvelope CreateSigningTemplateEnvelope(
        CreateSigningTemplateEnvelopeRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateSigningTemplateEnvelope(request.Id);
        var jsonRequest = BuildCreateSigningTemplateEnvelopeBody(request);
        var content = _httpClient.PostAsJson(url, jsonRequest,
            cts.Token);

        return _responseParser.ParseEnvelope(content, url);
    }

    /// <summary>
    ///     Creates an envelope from a signing template. The request takes the
    ///     properties of <see cref="CreateEnvelopeRequest" /> with one difference. A
    ///     document is named with the document id it has in the template, in place
    ///     of a source document id. The request must include every document of the
    ///     template, each one once. Every recipient needs a role of that document,
    ///     and every role needs exactly one recipient. The envelope gets its own
    ///     copy of every document and is created in the created status, so it is
    ///     sent with <see cref="SendEnvelope(SendEnvelopeRequest)" />. The returned
    ///     envelope carries the identifier of the template and the version it had
    ///     when the envelope was created.
    /// </summary>
    /// <param name="request">Create envelope from signing template request payload. See <see cref="CreateSigningTemplateEnvelopeRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created envelope metadata response.</returns>
    public async Task<PdfGateEnvelope> CreateSigningTemplateEnvelopeAsync(
        CreateSigningTemplateEnvelopeRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.CreateSigningTemplateEnvelope(request.Id);
        var jsonRequest = BuildCreateSigningTemplateEnvelopeBody(request);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.ParseEnvelope(content, url);
    }

    private static string BuildUpdateSigningTemplateBody(
        UpdateSigningTemplateRequest request)
    {
        // JsonOptions ignores null values, so only the properties that are
        // set are sent. The id goes in the URL, not in the body.
        return JsonSerializer.Serialize(new
        {
            name = request.Name,
            metadata = request.Metadata,
            documents = request.Documents
        }, JsonOptions);
    }

    private static string BuildCreateSigningTemplateEnvelopeBody(
        CreateSigningTemplateEnvelopeRequest request)
    {
        JsonObject body = JsonSerializer
            .SerializeToNode(request, JsonOptions)!.AsObject();

        // The id goes in the URL, not in the body. It is a required
        // property, which System.Text.Json does not let JsonIgnore skip, so
        // it is taken off the JSON object.
        body.Remove("id");

        // As in BuildCreateEnvelopeBody: "no branding" needs an explicit
        // null, which JsonOptions would leave out.
        if (request.NoBranding)
            body["brandingId"] = null;

        return body.ToJsonString(JsonOptions);
    }

    private PdfGateSigningTemplate ParseSigningTemplate(string content,
        string url)
    {
        return _responseParser.Parse<PdfGateSigningTemplate>(content, url,
            signingTemplate => !string.IsNullOrEmpty(signingTemplate.Id));
    }

    /// <summary>
    ///     Register a webhook endpoint to receive PDFGate event notifications.
    ///     The response includes a secret (returned only once, at creation time)
    ///     used to verify webhook payloads via <see cref="PdfGateWebhook.VerifySignature(string, string, string)" />.
    /// </summary>
    /// <param name="request">Create webhook request payload. See <see cref="CreateWebhookRequest" />.</param>
    /// <returns>Created webhook metadata, including the signing secret.</returns>
    public PdfGateWebhookResponse CreateWebhook(
        CreateWebhookRequest request)
    {
        return CreateWebhook(request, CancellationToken.None);
    }

    /// <summary>
    ///     Register a webhook endpoint to receive PDFGate event notifications.
    /// </summary>
    /// <param name="request">Create webhook request payload. See <see cref="CreateWebhookRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created webhook metadata, including the signing secret.</returns>
    public PdfGateWebhookResponse CreateWebhook(
        CreateWebhookRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.Webhook;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = _httpClient.PostAsJson(url, jsonRequest, cts.Token);

        return _responseParser.Parse<PdfGateWebhookResponse>(content, url);
    }

    /// <summary>
    ///     Register a webhook endpoint to receive PDFGate event notifications.
    /// </summary>
    /// <param name="request">Create webhook request payload. See <see cref="CreateWebhookRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created webhook metadata, including the signing secret.</returns>
    public async Task<PdfGateWebhookResponse> CreateWebhookAsync(
        CreateWebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.Webhook;
        var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
        var content = await _httpClient.PostAsJsonAsync(url, jsonRequest,
            cts.Token).ConfigureAwait(false);

        return _responseParser.Parse<PdfGateWebhookResponse>(content, url);
    }

    /// <summary>
    ///     Retrieve a registered webhook by ID. The secret is not returned by
    ///     this endpoint (only at creation time).
    /// </summary>
    /// <param name="request">Get webhook request payload. See <see cref="GetWebhookRequest" />.</param>
    /// <returns>Webhook metadata.</returns>
    public PdfGateWebhookResponse GetWebhook(
        GetWebhookRequest request)
    {
        return GetWebhook(request, CancellationToken.None);
    }

    /// <summary>
    ///     Retrieve a registered webhook by ID.
    /// </summary>
    /// <param name="request">Get webhook request payload. See <see cref="GetWebhookRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Webhook metadata.</returns>
    public PdfGateWebhookResponse GetWebhook(
        GetWebhookRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetWebhook(request.Id);
        var content = _httpClient.Get(url, cts.Token);

        return _responseParser.Parse<PdfGateWebhookResponse>(content, url);
    }

    /// <summary>
    ///     Retrieve a registered webhook by ID.
    /// </summary>
    /// <param name="request">Get webhook request payload. See <see cref="GetWebhookRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Webhook metadata.</returns>
    public async Task<PdfGateWebhookResponse> GetWebhookAsync(
        GetWebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetWebhook(request.Id);
        var content = await _httpClient.GetAsync(url, cts.Token)
            .ConfigureAwait(false);

        return _responseParser.Parse<PdfGateWebhookResponse>(content, url);
    }

    /// <summary>
    ///     Delete a registered webhook.
    /// </summary>
    /// <param name="request">Delete webhook request payload. See <see cref="DeleteWebhookRequest" />.</param>
    public void DeleteWebhook(
        DeleteWebhookRequest request)
    {
        DeleteWebhook(request, CancellationToken.None);
    }

    /// <summary>
    ///     Delete a registered webhook.
    /// </summary>
    /// <param name="request">Delete webhook request payload. See <see cref="DeleteWebhookRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public void DeleteWebhook(
        DeleteWebhookRequest request,
        CancellationToken cancellationToken)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetWebhook(request.Id);
        _httpClient.Delete(url, cts.Token);
    }

    /// <summary>
    ///     Delete a registered webhook.
    /// </summary>
    /// <param name="request">Delete webhook request payload. See <see cref="DeleteWebhookRequest" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task DeleteWebhookAsync(
        DeleteWebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        Guard.ThrowIfNull(request);

        using CancellationTokenSource cts =
            CreateTimeoutTokenSource(_requestTimeouts.DefaultEndpoint,
                cancellationToken);
        var url = ApiRoutes.GetWebhook(request.Id);
        await _httpClient.DeleteAsync(url, cts.Token).ConfigureAwait(false);
    }
}
