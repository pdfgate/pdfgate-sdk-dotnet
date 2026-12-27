using System.Net;
using System.Text;
using System.Text.Json;

using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.UnitTests;

public sealed class BrandingTests
{
    private const string BrandingBody = """
                                        {
                                          "id": "brd_123",
                                          "name": "Acme Corp",
                                          "isDefault": false,
                                          "logoUrl": "https://api.pdfgate.com/branding/logo/abc.png",
                                          "logoWidth": 240,
                                          "logoHeight": 60,
                                          "primaryColor": "#0055d4",
                                          "metadata": { "brand": "acme" },
                                          "createdAt": "2026-12-01T10:00:00.000Z",
                                          "updatedAt": "2026-12-02T11:00:00.000Z"
                                        }
                                        """;

    [Fact]
    public void CreateBranding_SendsMultipartWithLogoAndFieldsAndReturnsBranding()
    {
        byte[] logoBytes = Encoding.UTF8.GetBytes("fake-png");
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, BrandingBody);

        PdfGateBranding branding = client.CreateBranding(
            new CreateBrandingRequest
            {
                Name = "Acme Corp",
                Logo = new PdfGateFile
                {
                    Name = "logo.png",
                    Content = new MemoryStream(logoBytes)
                },
                PrimaryColor = "#0055d4",
                IsDefault = false,
                Metadata = new { Brand = "acme" }
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/branding", captured.Path);
        Assert.Equal(HttpMethod.Post, captured.Method);
        Assert.Equal("multipart/form-data", captured.MediaType);
        Assert.Equal(["logo", "name", "primaryColor", "isDefault", "metadata"],
            captured.Parts.Keys.ToArray());

        CapturedPart logo = captured.Parts["logo"];
        Assert.Equal("logo.png", logo.FileName);
        Assert.Equal("image/png", logo.MediaType);
        Assert.Equal(logoBytes, logo.Bytes);
        Assert.Equal("Acme Corp", captured.Parts["name"].Text);
        Assert.Equal("#0055d4", captured.Parts["primaryColor"].Text);
        Assert.Equal("false", captured.Parts["isDefault"].Text);
        Assert.Equal("""{"brand":"acme"}""", captured.Parts["metadata"].Text);

        Assert.Equal("brd_123", branding.Id);
        Assert.Equal("Acme Corp", branding.Name);
        Assert.False(branding.IsDefault);
        Assert.Equal("https://api.pdfgate.com/branding/logo/abc.png",
            branding.LogoUrl);
        Assert.Equal(240, branding.LogoWidth);
        Assert.Equal(60, branding.LogoHeight);
        Assert.Equal("#0055d4", branding.PrimaryColor);
        Assert.Equal("acme",
            branding.Metadata!.Value.GetProperty("brand").GetString());
        Assert.Equal(DateTimeOffset.Parse("2026-12-01T10:00:00.000Z"),
            branding.CreatedAt);
        Assert.Equal(DateTimeOffset.Parse("2026-12-02T11:00:00.000Z"),
            branding.UpdatedAt);
    }

    [Fact]
    public async Task CreateBrandingAsync_LeavesOptionalPartsOutAndSendsTrueForDefault()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, BrandingBody);

        await client.CreateBrandingAsync(
            new CreateBrandingRequest
            {
                Name = "Acme Corp",
                Logo = new PdfGateFile
                {
                    Name = "logo.jpg",
                    Content = new MemoryStream([1, 2, 3])
                }
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/branding", captured.Path);
        Assert.Equal(HttpMethod.Post, captured.Method);
        Assert.Equal(["logo", "name"], captured.Parts.Keys.ToArray());
        Assert.Equal("logo.jpg", captured.Parts["logo"].FileName);
        Assert.Equal("image/jpeg", captured.Parts["logo"].MediaType);
        Assert.Equal([1, 2, 3], captured.Parts["logo"].Bytes);

        var capturedDefault = new CapturedRequest();
        using PdfGateClient defaultClient = CreateClient(capturedDefault,
            HttpStatusCode.Created, BrandingBody);

        await defaultClient.CreateBrandingAsync(
            new CreateBrandingRequest
            {
                Name = "Acme Corp",
                Logo = new PdfGateFile
                {
                    Name = "logo.png",
                    Content = new MemoryStream([1])
                },
                IsDefault = true
            }, TestContext.Current.CancellationToken);

        Assert.Equal("true", capturedDefault.Parts["isDefault"].Text);
    }

    [Fact]
    public void CreateBranding_WithoutLogo_Throws()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, BrandingBody);

        Assert.Throws<ArgumentNullException>(() => client.CreateBranding(
            new CreateBrandingRequest
            {
                Name = "Acme Corp",
                Logo = null!
            }, TestContext.Current.CancellationToken));
        Assert.Null(captured.Path);
    }

    [Fact]
    public void ListBrandings_GetsBrandingsAndReturnsList()
    {
        const string responseBody = """
                                    {
                                      "brandings": [
                                        { "id": "brd_2", "name": "Second", "isDefault": true },
                                        { "id": "brd_1", "name": "First", "isDefault": false }
                                      ]
                                    }
                                    """;
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, responseBody);

        PdfGateBrandingList list =
            client.ListBrandings(TestContext.Current.CancellationToken);

        Assert.Equal("/brandings", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Null(captured.Body);
        Assert.Equal(2, list.Brandings.Count);
        Assert.Equal("brd_2", list.Brandings[0].Id);
        Assert.True(list.Brandings[0].IsDefault);
        Assert.Equal("First", list.Brandings[1].Name);
    }

    [Fact]
    public async Task ListBrandingsAsync_WithNoBrandings_ReturnsEmptyList()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, """{"brandings":[]}""");

        PdfGateBrandingList list = await client.ListBrandingsAsync(
            TestContext.Current.CancellationToken);

        Assert.Equal("/brandings", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Empty(list.Brandings);
    }

    [Fact]
    public void GetBranding_EscapesIdAndReturnsBranding()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, BrandingBody);

        PdfGateBranding branding = client.GetBranding(
            new GetBrandingRequest { Id = "brd/1 2" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd%2F1%202", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Equal("brd_123", branding.Id);
    }

    [Fact]
    public async Task GetBrandingAsync_WithMissingAndUnknownFields_DoesNotThrow()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK,
            """{"id":"brd_123","name":"Acme","isDefault":true,"brandNewField":{"a":1}}""");

        PdfGateBranding branding = await client.GetBrandingAsync(
            new GetBrandingRequest { Id = "brd_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal("brd_123", branding.Id);
        Assert.True(branding.IsDefault);
        Assert.Null(branding.LogoUrl);
        Assert.Null(branding.LogoWidth);
        Assert.Null(branding.LogoHeight);
        Assert.Null(branding.PrimaryColor);
        Assert.Null(branding.Metadata);
        Assert.Null(branding.CreatedAt);
        Assert.Null(branding.UpdatedAt);
    }

    [Fact]
    public void UpdateBranding_SendsJsonPatchAndAnEmptyColourRemovesIt()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK,
            """{"id":"brd_123","name":"Acme","isDefault":false,"logoWidth":240}""");

        PdfGateBranding branding = client.UpdateBranding(
            new UpdateBrandingRequest
            {
                Id = "brd_123",
                Name = "Acme",
                PrimaryColor = string.Empty
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal("PATCH", captured.Method!.Method);
        Assert.Equal("application/json", captured.MediaType);
        Assert.Equal("""{"name":"Acme","primaryColor":""}""", captured.Body);
        Assert.Equal("Acme", branding.Name);
        Assert.Null(branding.PrimaryColor);
        Assert.Equal(240, branding.LogoWidth);
    }

    [Fact]
    public async Task UpdateBrandingAsync_SendsOnlyTheGivenFieldsAsJson()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, BrandingBody);

        await client.UpdateBrandingAsync(
            new UpdateBrandingRequest
            {
                Id = "brd_123",
                PrimaryColor = "#1a1a1a",
                IsDefault = true,
                Metadata = new { Brand = "acme" }
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal("PATCH", captured.Method!.Method);
        Assert.Equal("application/json", captured.MediaType);
        Assert.Equal(
            """{"primaryColor":"#1a1a1a","isDefault":true,"metadata":{"brand":"acme"}}""",
            captured.Body);
    }

    [Fact]
    public void UpdateBranding_WithLogo_SendsMultipartPatchWithTheEmptyColour()
    {
        byte[] logoBytes = Encoding.UTF8.GetBytes("new-logo");
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, BrandingBody);

        PdfGateBranding branding = client.UpdateBranding(
            new UpdateBrandingRequest
            {
                Id = "brd_123",
                Logo = new PdfGateFile
                {
                    Name = "new.png",
                    Content = new MemoryStream(logoBytes)
                },
                PrimaryColor = string.Empty
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal("PATCH", captured.Method!.Method);
        Assert.Equal("multipart/form-data", captured.MediaType);
        Assert.Equal(["logo", "primaryColor"],
            captured.Parts.Keys.ToArray());
        Assert.Equal("new.png", captured.Parts["logo"].FileName);
        Assert.Equal("image/png", captured.Parts["logo"].MediaType);
        Assert.Equal(logoBytes, captured.Parts["logo"].Bytes);
        Assert.Equal(string.Empty, captured.Parts["primaryColor"].Text);
        Assert.Equal("brd_123", branding.Id);
    }

    [Fact]
    public async Task UpdateBrandingAsync_WithLogo_SendsMultipartPatchWithAllFields()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, BrandingBody);
        using var logo = new MemoryStream([9, 8, 7]);

        await client.UpdateBrandingAsync(
            new UpdateBrandingRequest
            {
                Id = "brd_123",
                Name = "Acme",
                Logo = new PdfGateFile
                {
                    Name = "new.jpeg",
                    Content = logo
                },
                PrimaryColor = "#1a1a1a",
                IsDefault = false,
                Metadata = new { Brand = "acme" }
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal("PATCH", captured.Method!.Method);
        Assert.Equal("multipart/form-data", captured.MediaType);
        Assert.Equal(["logo", "name", "primaryColor", "isDefault", "metadata"],
            captured.Parts.Keys.ToArray());
        Assert.Equal("image/jpeg", captured.Parts["logo"].MediaType);
        Assert.Equal([9, 8, 7], captured.Parts["logo"].Bytes);
        Assert.Equal("Acme", captured.Parts["name"].Text);
        Assert.Equal("#1a1a1a", captured.Parts["primaryColor"].Text);
        Assert.Equal("false", captured.Parts["isDefault"].Text);
        Assert.Equal("""{"brand":"acme"}""", captured.Parts["metadata"].Text);
    }

    [Fact]
    public void DeleteBranding_SendsDeleteAndAcceptsAnEmptyResponse()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.NoContent, string.Empty);

        client.DeleteBranding(new DeleteBrandingRequest { Id = "brd_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal(HttpMethod.Delete, captured.Method);
        Assert.Null(captured.Body);
    }

    [Fact]
    public async Task DeleteBrandingAsync_SendsDeleteAndAcceptsAnEmptyResponse()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.NoContent, string.Empty);

        await client.DeleteBrandingAsync(
            new DeleteBrandingRequest { Id = "brd_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/branding/brd_123", captured.Path);
        Assert.Equal(HttpMethod.Delete, captured.Method);
    }

    [Fact]
    public async Task GetBrandingAsync_WhenNotFound_ThrowsWithStatusCode()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.NotFound, """{"message":"Branding not found"}""");

        PdfGateException exception =
            await Assert.ThrowsAsync<PdfGateException>(async () =>
                await client.GetBrandingAsync(
                    new GetBrandingRequest { Id = "brd_missing" },
                    TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }

    private static PdfGateClient CreateClient(CapturedRequest captured,
        HttpStatusCode statusCode, string responseBody)
    {
        return new PdfGateClient("live_test_key",
            new TestHttpMessageHandler((request, _) =>
            {
                captured.Read(request);

                return new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(responseBody)
                };
            }));
    }

    private sealed class CapturedRequest
    {
        public string? Path
        {
            get;
            private set;
        }

        public HttpMethod? Method
        {
            get;
            private set;
        }

        public string? MediaType
        {
            get;
            private set;
        }

        public string? Body
        {
            get;
            private set;
        }

        public Dictionary<string, CapturedPart> Parts
        {
            get;
        } = [];

        public void Read(HttpRequestMessage request)
        {
            Path = request.RequestUri?.PathAndQuery;
            Method = request.Method;
            MediaType = request.Content?.Headers.ContentType?.MediaType;

            if (request.Content is MultipartFormDataContent form)
            {
                foreach (HttpContent part in form)
                {
                    var name = part.Headers.ContentDisposition?.Name
                        ?.Trim('"') ?? string.Empty;
                    byte[] bytes = part.ReadAsByteArrayAsync()
                        .GetAwaiter()
                        .GetResult();
                    Parts[name] = new CapturedPart(
                        part.Headers.ContentDisposition?.FileName?.Trim('"'),
                        part.Headers.ContentType?.MediaType,
                        bytes);
                }

                return;
            }

            Body = request.Content?.ReadAsStringAsync()
                .GetAwaiter()
                .GetResult();
        }
    }

    private sealed record CapturedPart(
        string? FileName,
        string? MediaType,
        byte[] Bytes)
    {
        public string Text => Encoding.UTF8.GetString(Bytes);
    }
}
