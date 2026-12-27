using System.Net;

using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.UnitTests;

public sealed class EnvelopeBrandingRequestTextViewersTests
{
    private const string MinimalEnvelopeBody = """
                                               {
                                                 "id": "env_123",
                                                 "status": "created",
                                                 "documents": [
                                                   {
                                                     "sourceDocumentId": "doc_123",
                                                     "recipients": [
                                                       {
                                                         "email": "anna@example.com",
                                                         "status": "pending",
                                                         "fields": []
                                                       }
                                                     ],
                                                     "status": "pending"
                                                   }
                                                 ],
                                                 "createdAt": "2026-01-01T00:00:00.000Z"
                                               }
                                               """;

    [Fact]
    public void CreateEnvelope_SendsBrandingSubjectNoteAndViewersAndParsesThem()
    {
        const string responseBody = """
                                    {
                                      "id": "env_123",
                                      "status": "created",
                                      "brandingId": "brd_123",
                                      "requestSubject": "Please sign {{documentName}}",
                                      "requestNote": "Hi {{recipientName}},\nplease sign.",
                                      "viewers": [
                                        {
                                          "email": "legal@example.com",
                                          "name": "Legal Team"
                                        },
                                        {
                                          "email": "audit@example.com",
                                          "name": "Audit",
                                          "previewLink": "https://sign.pdfgate.com/preview/abc"
                                        }
                                      ],
                                      "documents": [
                                        {
                                          "sourceDocumentId": "doc_123",
                                          "recipients": [
                                            {
                                              "email": "anna@example.com",
                                              "status": "pending",
                                              "requestSubject": "For you only",
                                              "requestNote": "A note for one recipient.",
                                              "fields": []
                                            }
                                          ],
                                          "status": "pending"
                                        }
                                      ],
                                      "createdAt": "2026-01-01T00:00:00.000Z"
                                    }
                                    """;

        string? requestPath = null;
        string? requestBody = null;
        HttpMethod? requestMethod = null;
        using var client = new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((request, _) =>
            {
                requestPath = request.RequestUri?.PathAndQuery;
                requestMethod = request.Method;
                requestBody = request.Content!.ReadAsStringAsync()
                    .GetAwaiter()
                    .GetResult();

                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent(responseBody)
                };
            }));

        PdfGateEnvelope envelope = client.CreateEnvelope(
            new CreateEnvelopeRequest
            {
                RequesterName = "John Doe",
                BrandingId = "brd_123",
                RequestSubject = "Please sign {{documentName}}",
                RequestNote = "Hi {{recipientName}},\nplease sign.",
                Viewers =
                [
                    new EnvelopeViewer
                    {
                        Email = "legal@example.com",
                        Name = "Legal Team"
                    }
                ],
                Documents =
                [
                    new EnvelopeDocument
                    {
                        SourceDocumentId = "doc_123",
                        Name = "Agreement",
                        Recipients =
                        [
                            new EnvelopeRecipient
                            {
                                Email = "anna@example.com",
                                Name = "Anna Smith",
                                RequestSubject = "For you only",
                                RequestNote = "A note for one recipient."
                            }
                        ]
                    }
                ]
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/envelope", requestPath);
        Assert.Equal(HttpMethod.Post, requestMethod);
        Assert.Equal(
            """{"documents":[{"sourceDocumentId":"doc_123","name":"Agreement","recipients":[{"email":"anna@example.com","name":"Anna Smith","requestSubject":"For you only","requestNote":"A note for one recipient."}]}],"requesterName":"John Doe","brandingId":"brd_123","requestSubject":"Please sign {{documentName}}","requestNote":"Hi {{recipientName}},\nplease sign.","viewers":[{"email":"legal@example.com","name":"Legal Team"}]}""",
            requestBody);

        Assert.Equal("brd_123", envelope.BrandingId);
        Assert.Equal("Please sign {{documentName}}", envelope.RequestSubject);
        Assert.Equal("Hi {{recipientName}},\nplease sign.",
            envelope.RequestNote);
        Assert.Equal(2, envelope.Viewers.Count);
        Assert.Equal("legal@example.com", envelope.Viewers[0].Email);
        Assert.Equal("Legal Team", envelope.Viewers[0].Name);
        Assert.Null(envelope.Viewers[0].PreviewLink);
        Assert.Equal("https://sign.pdfgate.com/preview/abc",
            envelope.Viewers[1].PreviewLink);

        EnvelopeRecipientResponse recipient =
            envelope.Documents[0].Recipients[0];
        Assert.Equal("For you only", recipient.RequestSubject);
        Assert.Equal("A note for one recipient.", recipient.RequestNote);
    }

    [Fact]
    public void CreateEnvelope_WithNoBranding_SendsBrandingIdNull()
    {
        string? requestBody = null;
        using PdfGateClient client = CreateClient(body => requestBody = body);

        PdfGateEnvelope envelope = client.CreateEnvelope(
            new CreateEnvelopeRequest
            {
                RequesterName = "John Doe",
                NoBranding = true,
                Documents = [CreateDocument()]
            }, TestContext.Current.CancellationToken);

        Assert.Equal(
            """{"documents":[{"sourceDocumentId":"doc_123","name":"Agreement","recipients":[{"email":"anna@example.com","name":"Anna Smith"}]}],"requesterName":"John Doe","brandingId":null}""",
            requestBody);
        Assert.Null(envelope.BrandingId);
    }

    [Fact]
    public async Task CreateEnvelopeAsync_NoBrandingWinsOverBrandingId()
    {
        string? requestBody = null;
        using PdfGateClient client = CreateClient(body => requestBody = body);

        await client.CreateEnvelopeAsync(
            new CreateEnvelopeRequest
            {
                RequesterName = "John Doe",
                BrandingId = "brd_123",
                NoBranding = true,
                RequestSubject = "Please sign",
                Documents = [CreateDocument()]
            }, TestContext.Current.CancellationToken);

        Assert.Equal(
            """{"documents":[{"sourceDocumentId":"doc_123","name":"Agreement","recipients":[{"email":"anna@example.com","name":"Anna Smith"}]}],"requesterName":"John Doe","brandingId":null,"requestSubject":"Please sign"}""",
            requestBody);
    }

    [Fact]
    public async Task CreateEnvelopeAsync_WithoutTheNewFields_LeavesThemOutOfTheBody()
    {
        string? requestBody = null;
        using PdfGateClient client = CreateClient(body => requestBody = body);

        PdfGateEnvelope envelope = await client.CreateEnvelopeAsync(
            new CreateEnvelopeRequest
            {
                RequesterName = "John Doe",
                Documents = [CreateDocument()]
            }, TestContext.Current.CancellationToken);

        Assert.Equal(
            """{"documents":[{"sourceDocumentId":"doc_123","name":"Agreement","recipients":[{"email":"anna@example.com","name":"Anna Smith"}]}],"requesterName":"John Doe"}""",
            requestBody);
        Assert.DoesNotContain("noBranding", requestBody);

        Assert.Null(envelope.BrandingId);
        Assert.Null(envelope.RequestSubject);
        Assert.Null(envelope.RequestNote);
        Assert.Empty(envelope.Viewers);
        Assert.Null(envelope.Documents[0].Recipients[0].RequestSubject);
        Assert.Null(envelope.Documents[0].Recipients[0].RequestNote);
    }

    [Fact]
    public void GetEnvelope_WithNullAndUnknownViewerValues_DoesNotThrow()
    {
        const string responseBody = """
                                    {
                                      "id": "env_123",
                                      "status": "completed",
                                      "brandingId": null,
                                      "requestSubject": null,
                                      "requestNote": null,
                                      "viewers": [
                                        { "email": "legal@example.com", "brandNewField": 1 }
                                      ],
                                      "documents": [],
                                      "createdAt": "2026-01-01T00:00:00.000Z"
                                    }
                                    """;
        using var client = new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((_, _) =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responseBody)
                }));

        PdfGateEnvelope envelope = client.GetEnvelope(
            new GetEnvelopeRequest { Id = "env_123" },
            TestContext.Current.CancellationToken);

        Assert.Null(envelope.BrandingId);
        Assert.Null(envelope.RequestSubject);
        Assert.Null(envelope.RequestNote);
        Assert.Single(envelope.Viewers);
        Assert.Equal("legal@example.com", envelope.Viewers[0].Email);
        Assert.Equal(string.Empty, envelope.Viewers[0].Name);
        Assert.Null(envelope.Viewers[0].PreviewLink);
    }

    private static EnvelopeDocument CreateDocument()
    {
        return new EnvelopeDocument
        {
            SourceDocumentId = "doc_123",
            Name = "Agreement",
            Recipients =
            [
                new EnvelopeRecipient
                {
                    Email = "anna@example.com",
                    Name = "Anna Smith"
                }
            ]
        };
    }

    private static PdfGateClient CreateClient(Action<string> onRequestBody)
    {
        return new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((request, _) =>
            {
                onRequestBody(request.Content!.ReadAsStringAsync()
                    .GetAwaiter()
                    .GetResult());

                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent(MinimalEnvelopeBody)
                };
            }));
    }
}
