using System.Net;

using PdfGate.net;
using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.AcceptanceTests;

/// <summary>
///     Acceptance tests for the change envelope recipient endpoint against the live API.
/// </summary>
[Collection(AcceptanceTestCollection.Name)]
public sealed class ChangeEnvelopeRecipientAcceptanceTests
    : IClassFixture<EnvelopeSourceDocumentFixture>
{
    private readonly PdfGateClientFixture _clientFixture;
    private readonly EnvelopeSourceDocumentFixture _documentFixture;

    /// <summary>
    ///     Initializes the test class with shared acceptance fixtures.
    /// </summary>
    public ChangeEnvelopeRecipientAcceptanceTests(
        PdfGateClientFixture clientFixture,
        EnvelopeSourceDocumentFixture documentFixture)
    {
        _clientFixture = clientFixture;
        _documentFixture = documentFixture;
    }

    /// <summary>
    ///     Creates a dedicated envelope with an embedded recipient, verifies
    ///     that the same recipient is refused as the new recipient, replaces
    ///     the recipient, and verifies the previous recipient is no longer on
    ///     the envelope. The recipients are embedded and the envelope is never
    ///     sent, so no emails are delivered.
    /// </summary>
    [Fact]
    public async Task ChangeEnvelopeRecipient_ReplacesRecipientAndKeepsEmbeddedFlag()
    {
        PdfGateClient client = _clientFixture.GetClientOrSkip();
        PdfGateDocumentResponse source =
            await _documentFixture.GetDocumentOrSkipAsync(client);

        var stamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        PdfGateRecipient recipient = await client.CreateRecipientAsync(
            new CreateRecipientRequest
            {
                Email = $"dotnet-sdk-change-{stamp}@example.com",
                Name = ".NET SDK Change Acceptance"
            }, TestContext.Current.CancellationToken);
        PdfGateRecipient newRecipient = await client.CreateRecipientAsync(
            new CreateRecipientRequest
            {
                Email = $"dotnet-sdk-change-new-{stamp}@example.com",
                Name = ".NET SDK Change Acceptance New"
            }, TestContext.Current.CancellationToken);

        PdfGateEnvelope envelope = await client.CreateEnvelopeAsync(
            new CreateEnvelopeRequest
            {
                RequesterName = "SDK Acceptance Tests",
                Documents =
                [
                    new EnvelopeDocument
                    {
                        SourceDocumentId = source.Id,
                        Name = "Change Recipient Agreement",
                        Recipients =
                        [
                            new EnvelopeRecipient
                            {
                                RecipientId = recipient.Id,
                                Embedded = true
                            }
                        ]
                    }
                ]
            }, TestContext.Current.CancellationToken);

        try
        {
            PdfGateException sameRecipient =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.ChangeEnvelopeRecipientAsync(
                        new ChangeEnvelopeRecipientRequest
                        {
                            Id = envelope.Id,
                            RecipientId = recipient.Id,
                            NewRecipientId = recipient.Id
                        }, TestContext.Current.CancellationToken));
            Assert.Equal(HttpStatusCode.BadRequest, sameRecipient.StatusCode);

            PdfGateEnvelope changed =
                await client.ChangeEnvelopeRecipientAsync(
                    new ChangeEnvelopeRecipientRequest
                    {
                        Id = envelope.Id,
                        RecipientId = recipient.Id,
                        DocumentIds = [source.Id],
                        NewRecipientId = newRecipient.Id
                    }, TestContext.Current.CancellationToken);

            Assert.Equal(envelope.Id, changed.Id);
            Assert.Single(changed.Documents[0].Recipients);

            EnvelopeRecipientResponse envelopeRecipient =
                changed.Documents[0].Recipients[0];
            Assert.Equal(newRecipient.Id, envelopeRecipient.RecipientId);
            Assert.Equal(newRecipient.Email, envelopeRecipient.Email);
            Assert.True(envelopeRecipient.Embedded);
            Assert.Equal(DocumentRecipientStatus.Pending,
                envelopeRecipient.Status);

            PdfGateException previousRecipient =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.ChangeEnvelopeRecipientAsync(
                        new ChangeEnvelopeRecipientRequest
                        {
                            Id = envelope.Id,
                            RecipientId = recipient.Id,
                            NewRecipientId = newRecipient.Id
                        }, TestContext.Current.CancellationToken));
            Assert.Equal(HttpStatusCode.NotFound,
                previousRecipient.StatusCode);
        }
        finally
        {
            await client.VoidEnvelopeAsync(new VoidEnvelopeRequest
            {
                Id = envelope.Id,
                Reason = "Acceptance test cleanup"
            }, TestContext.Current.CancellationToken);
            await client.DeleteEnvelopeAsync(new DeleteEnvelopeRequest
            {
                Id = envelope.Id
            }, TestContext.Current.CancellationToken);
        }
    }
}
