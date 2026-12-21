using System.Net;
using System.Text.Json;

using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.UnitTests;

public sealed class ChangeEnvelopeRecipientTests
{
    [Fact]
    public void ChangeEnvelopeRecipient_SendsRecipientIdsAndReturnsEnvelope()
    {
        const string responseBody = """
                                    {
                                      "id": "env_123",
                                      "status": "in_progress",
                                      "documents": [
                                        {
                                          "sourceDocumentId": "doc_123",
                                          "name": "Agreement",
                                          "recipients": [
                                            {
                                              "recipientId": "rec_new",
                                              "email": "maria@example.com",
                                              "role": "signer",
                                              "embedded": true,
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

        PdfGateEnvelope response = client.ChangeEnvelopeRecipient(
            new ChangeEnvelopeRecipientRequest
            {
                Id = "env_123",
                RecipientId = "rec_old",
                DocumentIds = ["doc_123"],
                NewRecipientId = "rec_new"
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/envelope/env_123/change-recipient", requestPath);
        Assert.Equal(HttpMethod.Post, requestMethod);
        Assert.Equal(
            """{"recipientId":"rec_old","documentIds":["doc_123"],"newRecipientId":"rec_new"}""",
            requestBody);
        Assert.Equal("env_123", response.Id);
        Assert.Equal(EnvelopeStatus.InProgress, response.Status);
        Assert.Equal("doc_123", response.Documents[0].SourceDocumentId);

        EnvelopeRecipientResponse recipient =
            response.Documents[0].Recipients[0];
        Assert.Equal("rec_new", recipient.RecipientId);
        Assert.Equal("maria@example.com", recipient.Email);
        Assert.True(recipient.Embedded);
        Assert.Equal(DocumentRecipientStatus.Pending, recipient.Status);
    }

    [Fact]
    public async Task
        ChangeEnvelopeRecipientAsync_LeavesDocumentIdsOutOfBodyWhenNotGiven()
    {
        const string responseBody = """
                                    {
                                      "id": "env_123",
                                      "status": "created",
                                      "documents": [],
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

                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.Created)
                    {
                        Content = new StringContent(responseBody)
                    });
            }));

        PdfGateEnvelope response = await client.ChangeEnvelopeRecipientAsync(
            new ChangeEnvelopeRecipientRequest
            {
                Id = "env_123",
                RecipientId = "rec_old",
                NewRecipientId = "rec_new"
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/envelope/env_123/change-recipient", requestPath);
        Assert.Equal(HttpMethod.Post, requestMethod);
        Assert.Equal(
            """{"recipientId":"rec_old","newRecipientId":"rec_new"}""",
            requestBody);
        Assert.Equal("env_123", response.Id);
        Assert.Equal(EnvelopeStatus.Created, response.Status);
    }

    [Fact]
    public async Task ChangeEnvelopeRecipientAsync_SendsDocumentIdsWhenGiven()
    {
        const string responseBody = """
                                    {
                                      "id": "env_123",
                                      "status": "in_progress",
                                      "documents": [],
                                      "createdAt": "2026-01-01T00:00:00.000Z"
                                    }
                                    """;

        string? requestBody = null;
        using var client = new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((request, _) =>
            {
                requestBody = request.Content!.ReadAsStringAsync()
                    .GetAwaiter()
                    .GetResult();

                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.Created)
                    {
                        Content = new StringContent(responseBody)
                    });
            }));

        await client.ChangeEnvelopeRecipientAsync(
            new ChangeEnvelopeRecipientRequest
            {
                Id = "env_123",
                RecipientId = "rec_old",
                DocumentIds = ["doc_123", "doc_456"],
                NewRecipientId = "rec_new"
            }, TestContext.Current.CancellationToken);

        Assert.Equal(
            """{"recipientId":"rec_old","documentIds":["doc_123","doc_456"],"newRecipientId":"rec_new"}""",
            requestBody);
    }

    [Fact]
    public void ChangeEnvelopeRecipient_EscapesTheEnvelopeIdInThePath()
    {
        string? requestPath = null;
        using var client = new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((request, _) =>
            {
                requestPath = request.RequestUri?.AbsolutePath;

                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent(
                        """{"id":"env 1/2","status":"created","documents":[]}""")
                };
            }));

        client.ChangeEnvelopeRecipient(new ChangeEnvelopeRecipientRequest
        {
            Id = "env 1/2",
            RecipientId = "rec_old",
            NewRecipientId = "rec_new"
        }, TestContext.Current.CancellationToken);

        Assert.Equal("/envelope/env%201%2F2/change-recipient", requestPath);
    }

    [Fact]
    public void ChangeEnvelopeRecipient_ThrowsPdfGateExceptionOnApiError()
    {
        using var client = new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((_, _) =>
                new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent(
                        """{"statusCode":400,"message":"The new recipient must be different"}""")
                }));

        PdfGateException exception = Assert.Throws<PdfGateException>(() =>
            client.ChangeEnvelopeRecipient(
                new ChangeEnvelopeRecipientRequest
                {
                    Id = "env_123",
                    RecipientId = "rec_old",
                    NewRecipientId = "rec_old"
                }, TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
    }

    [Fact]
    public void WebhookEventType_EnvelopeRecipientChanged_RoundTrips()
    {
        var serialized = JsonSerializer.Serialize(
            WebhookEventType.EnvelopeRecipientChanged);
        Assert.Equal("\"envelope.recipient.changed\"", serialized);

        WebhookEventType deserialized =
            JsonSerializer.Deserialize<WebhookEventType>(serialized);
        Assert.Equal(WebhookEventType.EnvelopeRecipientChanged,
            deserialized);
    }

    [Fact]
    public void CreateWebhook_SendsAndParsesEnvelopeRecipientChanged()
    {
        const string responseBody = """
                                    {
                                      "id": "wh_123",
                                      "url": "https://example.com/hook",
                                      "status": "active",
                                      "eventTypes": [
                                        "envelope.recipient.activated",
                                        "envelope.recipient.changed"
                                      ],
                                      "createdAt": "2026-01-01T00:00:00.000Z"
                                    }
                                    """;

        string? requestBody = null;
        using var client = new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((request, _) =>
            {
                requestBody = request.Content!.ReadAsStringAsync()
                    .GetAwaiter()
                    .GetResult();

                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent(responseBody)
                };
            }));

        PdfGateWebhookResponse webhook = client.CreateWebhook(
            new CreateWebhookRequest
            {
                Url = "https://example.com/hook",
                EventTypes =
                [
                    WebhookEventType.EnvelopeRecipientActivated,
                    WebhookEventType.EnvelopeRecipientChanged
                ]
            }, TestContext.Current.CancellationToken);

        Assert.Contains(
            "\"eventTypes\":[\"envelope.recipient.activated\",\"envelope.recipient.changed\"]",
            requestBody);
        Assert.Equal(
            new[]
            {
                WebhookEventType.EnvelopeRecipientActivated,
                WebhookEventType.EnvelopeRecipientChanged
            }, webhook.EventTypes);
    }
}
