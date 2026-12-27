using System.Net;

using PdfGate.net;
using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.AcceptanceTests;

/// <summary>
///     Acceptance tests for the branding endpoints and for the branding,
///     email subject, email note and viewers of an envelope against the live
///     API.
/// </summary>
[Collection(AcceptanceTestCollection.Name)]
public sealed class BrandingAcceptanceTests
    : IClassFixture<EnvelopeSourceDocumentFixture>
{
    // A 240 x 60 and a 120 x 120 pixel PNG.
    private const string LogoPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAPAAAAA8CAIAAADXHaAKAAAAiUlEQVR42u3SAQkAAAzDsJm88wuajxGIgtLkHnZIgKHB0GBoMDSGBkODocHQYGgMDYYGQ4OhwdAYGgwNhgZDg6ExNBgaDA2GBkNjaDA0GBoMDYbG0GBoMDQYGgyNocHQYGgwNIYGQ4OhwdBgaAwNhgZDg6HB0BgaDA2GBkODoTE0GBoMDYYGQ7Ov04xGEOJpAXQAAAAASUVORK5CYII=";

    private const string NewLogoPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAHgAAAB4CAIAAAC2BqGFAAAArklEQVR42u3QMQEAAAwCIEPYP6sttgcikHIiCkSLRrRo0YgWjWjRohEtGtGiRSNaNKJFi0a0aESLFo1o0YgWLRrRohEtWjSiRSNatGhEi0a0aNGIFo1o0aIRLRrRokUjWjSiRYtGtGhEixaNaNGIFi0a0aIRLVo0okUjWrRoRItGtGjRiBaNaNGiES0a0aJFI1o0okWLRrRoRIsWjWjRiBYtGtGiES1aNKJFI/rfAKziL8Rn5gX8AAAAAElFTkSuQmCC";

    private readonly PdfGateClientFixture _clientFixture;
    private readonly EnvelopeSourceDocumentFixture _documentFixture;

    /// <summary>
    ///     Initializes the test class with shared acceptance fixtures.
    /// </summary>
    public BrandingAcceptanceTests(
        PdfGateClientFixture clientFixture,
        EnvelopeSourceDocumentFixture documentFixture)
    {
        _clientFixture = clientFixture;
        _documentFixture = documentFixture;
    }

    /// <summary>
    ///     Runs the nine branding checks in order on one branding: create,
    ///     refuse a colour that is too light, get and list, rename and remove
    ///     the colour, replace the logo, create an envelope with the branding,
    ///     the email subject and note and a viewer, create an envelope with
    ///     no branding, refuse an unknown placeholder and a viewer who is
    ///     also a recipient, and delete. The branding is never marked as the
    ///     default, so the account's own default stays as it is. The
    ///     envelopes are never sent, so no emails are delivered.
    /// </summary>
    [Fact]
    public async Task Branding_FullLifecycleWithEnvelopes()
    {
        PdfGateClient client = _clientFixture.GetClientOrSkip();
        PdfGateDocumentResponse source =
            await _documentFixture.GetDocumentOrSkipAsync(client);
        CancellationToken cancellationToken =
            TestContext.Current.CancellationToken;
        var stamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        PdfGateBranding? branding = null;
        var brandingDeleted = false;
        var envelopes = new List<PdfGateEnvelope>();

        try
        {
            // 1. CreateBranding uploads the logo and returns the branding.
            branding = await client.CreateBrandingAsync(
                new CreateBrandingRequest
                {
                    Name = ".NET SDK Acceptance",
                    Logo = Logo("logo.png", LogoPngBase64),
                    PrimaryColor = "#0055d4",
                    Metadata = new { source = "dotnet-sdk-acceptance" }
                }, cancellationToken);

            Assert.False(string.IsNullOrEmpty(branding.Id));
            Assert.Equal(".NET SDK Acceptance", branding.Name);
            Assert.False(branding.IsDefault);
            Assert.Equal(240, branding.LogoWidth);
            Assert.Equal(60, branding.LogoHeight);
            Assert.Equal("#0055d4", branding.PrimaryColor);
            Assert.Equal("dotnet-sdk-acceptance",
                branding.Metadata!.Value.GetProperty("source").GetString());
            Assert.Matches(@"/branding/logo/.+\.png$", branding.LogoUrl);
            Assert.NotNull(branding.CreatedAt);
            Passed(1);

            // 2. CreateBranding refuses a colour that is too light for white text.
            PdfGateException lightColour =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.CreateBrandingAsync(
                        new CreateBrandingRequest
                        {
                            Name = ".NET SDK Acceptance Light",
                            Logo = Logo("logo.png", LogoPngBase64),
                            PrimaryColor = "#ffffff"
                        }, cancellationToken));
            Assert.Equal(HttpStatusCode.BadRequest, lightColour.StatusCode);
            Passed(2);

            // 3. GetBranding and ListBrandings return the branding.
            PdfGateBranding fetched = client.GetBranding(
                new GetBrandingRequest { Id = branding.Id },
                cancellationToken);
            Assert.Equal(branding.Id, fetched.Id);
            Assert.Equal(branding.LogoUrl, fetched.LogoUrl);

            PdfGateBrandingList list =
                await client.ListBrandingsAsync(cancellationToken);
            Assert.Contains(list.Brandings, item => item.Id == branding.Id);
            Passed(3);

            // 4. UpdateBranding changes the name and removes the colour with an empty string.
            PdfGateBranding renamed = await client.UpdateBrandingAsync(
                new UpdateBrandingRequest
                {
                    Id = branding.Id,
                    Name = ".NET SDK Acceptance Renamed",
                    PrimaryColor = string.Empty
                }, cancellationToken);

            Assert.Equal(".NET SDK Acceptance Renamed", renamed.Name);
            Assert.Null(renamed.PrimaryColor);
            Assert.Equal("dotnet-sdk-acceptance",
                renamed.Metadata!.Value.GetProperty("source").GetString());
            Assert.Equal(240, renamed.LogoWidth);
            Passed(4);

            // 5. UpdateBranding replaces the logo and keeps its address.
            PdfGateBranding newLogo = client.UpdateBranding(
                new UpdateBrandingRequest
                {
                    Id = branding.Id,
                    Logo = Logo("new-logo.png", NewLogoPngBase64),
                    PrimaryColor = "#1a1a1a"
                }, cancellationToken);

            Assert.Equal(120, newLogo.LogoWidth);
            Assert.Equal(120, newLogo.LogoHeight);
            Assert.Equal(branding.LogoUrl, newLogo.LogoUrl);
            Assert.Equal("#1a1a1a", newLogo.PrimaryColor);
            Assert.Equal(".NET SDK Acceptance Renamed", newLogo.Name);
            Passed(5);

            // 6. CreateEnvelope takes the branding, the email subject and note and the viewers.
            const string note =
                "Hi {{recipientName}},\n{{requesterName}} asks you to sign.";
            var viewerEmail = $"dotnet-sdk-viewer-{stamp}@example.com";
            PdfGateEnvelope envelope = await client.CreateEnvelopeAsync(
                new CreateEnvelopeRequest
                {
                    RequesterName = "SDK Acceptance Tests",
                    BrandingId = branding.Id,
                    RequestSubject = "Please sign {{documentName}}",
                    RequestNote = note,
                    Viewers =
                    [
                        new EnvelopeViewer
                        {
                            Email = viewerEmail,
                            Name = ".NET SDK Viewer"
                        }
                    ],
                    Documents =
                    [
                        new EnvelopeDocument
                        {
                            SourceDocumentId = source.Id,
                            Name = "Branding Agreement",
                            Recipients =
                            [
                                new EnvelopeRecipient
                                {
                                    Email =
                                        $"dotnet-sdk-branding-{stamp}@example.com",
                                    Name = ".NET SDK Branding Acceptance",
                                    RequestSubject = "For you only",
                                    RequestNote =
                                        "This message is for one recipient."
                                }
                            ]
                        }
                    ]
                }, cancellationToken);
            envelopes.Add(envelope);

            Assert.Equal(branding.Id, envelope.BrandingId);
            Assert.Equal("Please sign {{documentName}}",
                envelope.RequestSubject);
            Assert.Equal(note, envelope.RequestNote);
            Assert.Single(envelope.Viewers);
            Assert.Equal(viewerEmail, envelope.Viewers[0].Email);
            Assert.Equal(".NET SDK Viewer", envelope.Viewers[0].Name);
            Assert.Null(envelope.Viewers[0].PreviewLink);

            EnvelopeRecipientResponse recipient =
                envelope.Documents[0].Recipients[0];
            Assert.Equal("For you only", recipient.RequestSubject);
            Assert.Equal("This message is for one recipient.",
                recipient.RequestNote);

            PdfGateEnvelope fetchedEnvelope = await client.GetEnvelopeAsync(
                new GetEnvelopeRequest { Id = envelope.Id },
                cancellationToken);
            Assert.Equal(branding.Id, fetchedEnvelope.BrandingId);
            Assert.Single(fetchedEnvelope.Viewers);
            Passed(6);

            // 7. CreateEnvelope with NoBranding creates an envelope without a branding.
            PdfGateEnvelope noBranding = await client.CreateEnvelopeAsync(
                new CreateEnvelopeRequest
                {
                    RequesterName = "SDK Acceptance Tests",
                    NoBranding = true,
                    Documents =
                    [
                        new EnvelopeDocument
                        {
                            SourceDocumentId = source.Id,
                            Name = "No Branding Agreement",
                            Recipients =
                            [
                                new EnvelopeRecipient
                                {
                                    Email =
                                        $"dotnet-sdk-nobrand-{stamp}@example.com",
                                    Name = ".NET SDK No Branding"
                                }
                            ]
                        }
                    ]
                }, cancellationToken);
            envelopes.Add(noBranding);

            Assert.Null(noBranding.BrandingId);
            Assert.Empty(noBranding.Viewers);
            Assert.Null(noBranding.RequestSubject);
            Passed(7);

            // 8. CreateEnvelope refuses an unknown placeholder and a viewer who is also a recipient.
            var refusedEmail = $"dotnet-sdk-refused-{stamp}@example.com";
            EnvelopeDocument refusedDocument = new()
            {
                SourceDocumentId = source.Id,
                Name = "Refused Agreement",
                Recipients =
                [
                    new EnvelopeRecipient
                    {
                        Email = refusedEmail,
                        Name = ".NET SDK Refused"
                    }
                ]
            };

            PdfGateException unknownPlaceholder =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.CreateEnvelopeAsync(
                        new CreateEnvelopeRequest
                        {
                            RequesterName = "SDK Acceptance Tests",
                            RequestSubject = "Hello {{unknownPlaceholder}}",
                            Documents = [refusedDocument]
                        }, cancellationToken));
            Assert.Equal(HttpStatusCode.BadRequest,
                unknownPlaceholder.StatusCode);
            Assert.Contains("unknownPlaceholder",
                unknownPlaceholder.ResponseBody);

            PdfGateException viewerIsRecipient =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.CreateEnvelopeAsync(
                        new CreateEnvelopeRequest
                        {
                            RequesterName = "SDK Acceptance Tests",
                            Viewers =
                            [
                                new EnvelopeViewer
                                {
                                    Email = refusedEmail,
                                    Name = "Also A Recipient"
                                }
                            ],
                            Documents = [refusedDocument]
                        }, cancellationToken));
            Assert.Equal(HttpStatusCode.BadRequest,
                viewerIsRecipient.StatusCode);
            Passed(8);

            // 9. DeleteBranding removes the branding.
            await client.DeleteBrandingAsync(
                new DeleteBrandingRequest { Id = branding.Id },
                cancellationToken);
            brandingDeleted = true;

            PdfGateException deleted =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.GetBrandingAsync(
                        new GetBrandingRequest { Id = branding.Id },
                        cancellationToken));
            Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
            Passed(9);
        }
        finally
        {
            // Every step is tried, so one failed call leaves nothing else
            // behind.
            foreach (PdfGateEnvelope envelope in envelopes)
            {
                try
                {
                    await client.VoidEnvelopeAsync(new VoidEnvelopeRequest
                    {
                        Id = envelope.Id,
                        Reason = "Acceptance test cleanup"
                    }, CancellationToken.None);
                }
                catch (PdfGateException)
                {
                    // The delete below still removes the envelope.
                }

                try
                {
                    await client.DeleteEnvelopeAsync(new DeleteEnvelopeRequest
                    {
                        Id = envelope.Id
                    }, CancellationToken.None);
                }
                catch (PdfGateException)
                {
                    // Cleanup is best effort.
                }
            }

            if (branding is not null && !brandingDeleted)
            {
                try
                {
                    await client.DeleteBrandingAsync(
                        new DeleteBrandingRequest { Id = branding.Id },
                        CancellationToken.None);
                }
                catch (PdfGateException)
                {
                    // Cleanup is best effort.
                }
            }
        }
    }

    private static PdfGateFile Logo(string name, string base64)
    {
        return new PdfGateFile
        {
            Name = name,
            Content = new MemoryStream(Convert.FromBase64String(base64))
        };
    }

    private static void Passed(int check)
    {
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"Branding check {check} of 9 passed.");
    }
}
