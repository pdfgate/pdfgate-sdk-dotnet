using System.Globalization;

namespace PdfGate.net;

internal static class ApiRoutes
{
    internal const string GeneratePdf = "v1/generate/pdf";
    internal const string CreateEnvelope = "envelope";
    internal const string FlattenPdf = "forms/flatten";
    internal const string AddFormFields = "forms/fields";
    internal const string ExtractPdfFormData = "forms/extract-data";
    internal const string WatermarkPdf = "watermark/pdf";
    internal const string ProtectPdf = "protect/pdf";
    internal const string CompressPdf = "compress/pdf";
    internal const string UploadFile = "upload";
    internal const string Webhook = "webhook";
    internal const string CreateRecipient = "recipient";
    internal const string CreateBranding = "branding";
    internal const string ListBrandings = "brandings";
    internal const string CreateSigningTemplate = "signing-template";

    internal static string GetDocument(string documentId,
        long? preSignedUrlExpiresIn = null)
    {
        var escapedDocumentId = Uri.EscapeDataString(documentId);
        if (!preSignedUrlExpiresIn.HasValue)
            return $"document/{escapedDocumentId}";

        return
            $"document/{escapedDocumentId}?preSignedUrlExpiresIn={preSignedUrlExpiresIn.Value.ToString(CultureInfo.InvariantCulture)}";
    }

    internal static string GetFile(string documentId)
    {
        return $"file/{Uri.EscapeDataString(documentId)}";
    }

    internal static string SendEnvelope(string envelopeId)
    {
        return $"envelope/{Uri.EscapeDataString(envelopeId)}/send";
    }

    internal static string GetEnvelope(string envelopeId)
    {
        return $"envelope/{Uri.EscapeDataString(envelopeId)}";
    }

    internal static string VoidEnvelope(string envelopeId)
    {
        return $"envelope/{Uri.EscapeDataString(envelopeId)}/void";
    }

    internal static string DeleteEnvelope(string envelopeId)
    {
        return $"envelope/{Uri.EscapeDataString(envelopeId)}";
    }

    internal static string CreateEmbedLink(string envelopeId)
    {
        return $"envelope/{Uri.EscapeDataString(envelopeId)}/embed-link";
    }

    internal static string ChangeEnvelopeRecipient(string envelopeId)
    {
        return
            $"envelope/{Uri.EscapeDataString(envelopeId)}/change-recipient";
    }

    internal static string ListRecipients(string email)
    {
        return $"recipients?email={Uri.EscapeDataString(email)}";
    }

    internal static string GetRecipient(string recipientId)
    {
        return $"recipient/{Uri.EscapeDataString(recipientId)}";
    }

    internal static string DeleteRecipient(string recipientId)
    {
        return $"recipient/{Uri.EscapeDataString(recipientId)}";
    }

    internal static string RequestRecipientSignature(string recipientId)
    {
        return
            $"recipient/{Uri.EscapeDataString(recipientId)}/signature/request";
    }

    internal static string RemoveRecipientSignature(string recipientId)
    {
        return $"recipient/{Uri.EscapeDataString(recipientId)}/signature";
    }

    internal static string DeleteDocument(string documentId)
    {
        return $"document/{Uri.EscapeDataString(documentId)}";
    }

    internal static string GetWebhook(string webhookId)
    {
        return $"webhook/{Uri.EscapeDataString(webhookId)}";
    }

    internal static string GetBranding(string brandingId)
    {
        return $"branding/{Uri.EscapeDataString(brandingId)}";
    }

    internal static string ListSigningTemplates(int? page = null,
        int? limit = null)
    {
        var query = new List<string>();
        if (page.HasValue)
            query.Add(
                $"page={page.Value.ToString(CultureInfo.InvariantCulture)}");

        if (limit.HasValue)
            query.Add(
                $"limit={limit.Value.ToString(CultureInfo.InvariantCulture)}");

        return query.Count == 0
            ? "signing-templates"
            : $"signing-templates?{string.Join("&", query)}";
    }

    internal static string GetSigningTemplate(string signingTemplateId)
    {
        return $"signing-template/{Uri.EscapeDataString(signingTemplateId)}";
    }

    internal static string CreateSigningTemplateEnvelope(
        string signingTemplateId)
    {
        return
            $"signing-template/{Uri.EscapeDataString(signingTemplateId)}/envelope";
    }
}
