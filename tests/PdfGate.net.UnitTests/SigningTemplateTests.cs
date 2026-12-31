using System.Net;
using System.Text.Json;

using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.UnitTests;

public sealed class SigningTemplateTests
{
    private const string SigningTemplateBody = """
                                               {
                                                 "id": "tpl_123",
                                                 "name": "Employment contract",
                                                 "version": 2,
                                                 "documents": [
                                                   {
                                                     "documentId": "tdoc_1",
                                                     "name": "Contract",
                                                     "roles": [
                                                       {
                                                         "name": "employee",
                                                         "fields": [
                                                           { "name": "employee_name", "type": "text", "required": true, "page": 1, "description": "Full name", "maxLength": 80, "disabled": false, "value": "Anna" },
                                                           { "name": "start_date", "type": "date", "required": true, "page": 1, "format": "dd/mm/yyyy", "disabled": false },
                                                           { "name": "signed_at", "type": "datetime", "required": false, "autoFill": true },
                                                           { "name": "newsletter", "type": "checkbox", "required": false, "checked": true, "value": true },
                                                           {
                                                             "name": "contract_type",
                                                             "type": "radio",
                                                             "required": true,
                                                             "value": 2,
                                                             "options": [
                                                               { "label": "Full time", "value": 1, "page": 1, "buttonValue": "full" },
                                                               { "label": "Part time", "value": { "hours": 20 } },
                                                               { "label": "No value" }
                                                             ]
                                                           }
                                                         ]
                                                       },
                                                       {
                                                         "name": "manager",
                                                         "fields": [
                                                           { "name": "manager_signature", "type": "signature", "required": true, "page": 2, "disabled": false }
                                                         ]
                                                       }
                                                     ]
                                                   }
                                                 ],
                                                 "metadata": { "department": "hr" },
                                                 "createdAt": "2024-02-13T15:56:12.607Z",
                                                 "updatedAt": "2024-03-01T10:20:45.000Z"
                                               }
                                               """;

    private const string NewSigningTemplateBody = """
                                                  {
                                                    "id": "tpl_123",
                                                    "name": "Employment contract",
                                                    "documents": [
                                                      {
                                                        "documentId": "tdoc_1",
                                                        "name": "Contract",
                                                        "roles": [
                                                          { "name": "Recipient 1", "fields": [] }
                                                        ]
                                                      }
                                                    ],
                                                    "createdAt": "2024-02-13T15:56:12.607Z"
                                                  }
                                                  """;

    private const string TemplateEnvelopeBody = """
                                                {
                                                  "id": "env_123",
                                                  "status": "created",
                                                  "template": { "id": "tpl_123", "version": 3 },
                                                  "documents": [
                                                    {
                                                      "sourceDocumentId": "doc_copy_1",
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
    public void CreateSigningTemplate_PostsNameDocumentsAndMetadataAndReturnsSigningTemplate()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, SigningTemplateBody);

        PdfGateSigningTemplate template = client.CreateSigningTemplate(
            new CreateSigningTemplateRequest
            {
                Name = "Employment contract",
                Documents =
                [
                    new SigningTemplateDocument
                    {
                        SourceDocumentId = "doc_123",
                        Name = "Contract"
                    }
                ],
                Metadata = new { Department = "hr" }
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template", captured.Path);
        Assert.Equal(HttpMethod.Post, captured.Method);
        Assert.Equal("application/json", captured.MediaType);
        Assert.Equal(
            """{"name":"Employment contract","documents":[{"sourceDocumentId":"doc_123","name":"Contract"}],"metadata":{"department":"hr"}}""",
            captured.Body);

        Assert.Equal("tpl_123", template.Id);
        Assert.Equal("Employment contract", template.Name);
        Assert.Equal(2, template.Version);
        Assert.Equal("hr",
            template.Metadata!.Value.GetProperty("department").GetString());
        Assert.Equal(DateTimeOffset.Parse("2024-02-13T15:56:12.607Z"),
            template.CreatedAt);
        Assert.Equal(DateTimeOffset.Parse("2024-03-01T10:20:45.000Z"),
            template.UpdatedAt);

        SigningTemplateDocumentResponse document =
            Assert.Single(template.Documents);
        Assert.Equal("tdoc_1", document.DocumentId);
        Assert.Equal("Contract", document.Name);
        Assert.Equal(["employee", "manager"],
            document.Roles.Select(role => role.Name).ToArray());

        IReadOnlyList<SigningTemplateFieldResponse> fields =
            document.Roles[0].Fields;
        Assert.Equal(5, fields.Count);

        SigningTemplateFieldResponse name = fields[0];
        Assert.Equal("employee_name", name.Name);
        Assert.Equal(DocumentFieldType.Text, name.Type);
        Assert.True(name.Required);
        Assert.Equal(1, name.Page);
        Assert.Equal("Full name", name.Description);
        Assert.Equal(80, name.MaxLength);
        Assert.False(name.Disabled);
        Assert.Equal("Anna", name.Value!.Value.GetString());
        Assert.Null(name.Format);
        Assert.Null(name.AutoFill);
        Assert.Null(name.Checked);
        Assert.Null(name.Options);

        Assert.Equal(DocumentFieldType.Date, fields[1].Type);
        Assert.Equal("dd/mm/yyyy", fields[1].Format);
        Assert.Null(fields[1].Value);

        Assert.Equal(DocumentFieldType.Datetime, fields[2].Type);
        Assert.False(fields[2].Required);
        Assert.True(fields[2].AutoFill);
        Assert.Null(fields[2].Page);
        Assert.Null(fields[2].Disabled);

        Assert.Equal(DocumentFieldType.Checkbox, fields[3].Type);
        Assert.True(fields[3].Checked);
        Assert.Equal(JsonValueKind.True, fields[3].Value!.Value.ValueKind);

        SigningTemplateFieldResponse radio = fields[4];
        Assert.Equal(DocumentFieldType.RadioButton, radio.Type);
        Assert.Equal(2, radio.Value!.Value.GetInt32());
        Assert.Equal(3, radio.Options!.Count);
        Assert.Equal("Full time", radio.Options[0].Label);
        Assert.Equal(1, radio.Options[0].Value!.Value.GetInt32());
        Assert.Equal(1, radio.Options[0].Page);
        Assert.Equal("full", radio.Options[0].ButtonValue);
        Assert.Equal(20,
            radio.Options[1].Value!.Value.GetProperty("hours").GetInt32());
        Assert.Null(radio.Options[1].Page);
        Assert.Null(radio.Options[1].ButtonValue);
        Assert.Null(radio.Options[2].Value);

        SigningTemplateFieldResponse signature =
            Assert.Single(document.Roles[1].Fields);
        Assert.Equal("manager_signature", signature.Name);
        Assert.Equal(DocumentFieldType.Signature, signature.Type);
        Assert.Equal(2, signature.Page);
    }

    [Fact]
    public async Task CreateSigningTemplateAsync_WithoutMetadata_LeavesItOutAndParsesATemplateWithoutVersion()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, NewSigningTemplateBody);

        PdfGateSigningTemplate template =
            await client.CreateSigningTemplateAsync(
                new CreateSigningTemplateRequest
                {
                    Name = "Employment contract",
                    Documents =
                    [
                        new SigningTemplateDocument
                        {
                            SourceDocumentId = "doc_1",
                            Name = "Contract"
                        },
                        new SigningTemplateDocument
                        {
                            SourceDocumentId = "doc_2",
                            Name = "Annex"
                        }
                    ]
                }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template", captured.Path);
        Assert.Equal(HttpMethod.Post, captured.Method);
        Assert.Equal(
            """{"name":"Employment contract","documents":[{"sourceDocumentId":"doc_1","name":"Contract"},{"sourceDocumentId":"doc_2","name":"Annex"}]}""",
            captured.Body);

        Assert.Equal("tpl_123", template.Id);
        Assert.Null(template.Version);
        Assert.Null(template.UpdatedAt);
        Assert.Null(template.Metadata);
        Assert.NotNull(template.CreatedAt);
        Assert.Equal("Recipient 1", template.Documents[0].Roles[0].Name);
        Assert.Empty(template.Documents[0].Roles[0].Fields);
    }

    [Fact]
    public void CreateSigningTemplate_WithNullRequest_Throws()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, SigningTemplateBody);

        Assert.Throws<ArgumentNullException>(() =>
            client.CreateSigningTemplate(null!,
                TestContext.Current.CancellationToken));
        Assert.Null(captured.Path);
    }

    [Fact]
    public void ListSigningTemplates_WithoutArguments_SendsNoQueryStringAndReturnsThePage()
    {
        const string responseBody = """
                                    {
                                      "signingTemplates": [
                                        { "id": "tpl_2", "name": "Second", "version": 4, "documents": [] },
                                        { "id": "tpl_1", "name": "First", "documents": [] }
                                      ],
                                      "pagination": { "page": 1, "limit": 20, "totalRecords": 2, "totalPages": 1 }
                                    }
                                    """;
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, responseBody);

#pragma warning disable xUnit1051 // The overload without a token is the one under test.
        PdfGateSigningTemplateList list = client.ListSigningTemplates();
#pragma warning restore xUnit1051

        Assert.Equal("/signing-templates", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Null(captured.Body);
        Assert.Equal(2, list.SigningTemplates.Count);
        Assert.Equal("tpl_2", list.SigningTemplates[0].Id);
        Assert.Equal(4, list.SigningTemplates[0].Version);
        Assert.Equal("First", list.SigningTemplates[1].Name);
        Assert.Null(list.SigningTemplates[1].Version);
        Assert.Equal(1, list.Pagination.Page);
        Assert.Equal(20, list.Pagination.Limit);
        Assert.Equal(2, list.Pagination.TotalRecords);
        Assert.Equal(1, list.Pagination.TotalPages);
    }

    [Fact]
    public async Task ListSigningTemplatesAsync_WithoutArguments_SendsNoQueryString()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK,
            """{"signingTemplates":[],"pagination":{"page":1,"limit":20,"totalRecords":0,"totalPages":0}}""");

        PdfGateSigningTemplateList list =
            await client.ListSigningTemplatesAsync(
                TestContext.Current.CancellationToken);

        Assert.Equal("/signing-templates", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Empty(list.SigningTemplates);
        Assert.Equal(0, list.Pagination.TotalRecords);
        Assert.Equal(0, list.Pagination.TotalPages);
    }

    [Fact]
    public void ListSigningTemplates_WithAnEmptyRequestOrOnlyAToken_SendsNoQueryString()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, """{"signingTemplates":[]}""");

#pragma warning disable xUnit1051 // The overload without a token is the one under test.
        PdfGateSigningTemplateList list = client.ListSigningTemplates(
            new ListSigningTemplatesRequest());
#pragma warning restore xUnit1051

        Assert.Equal("/signing-templates", captured.Path);
        Assert.Empty(list.SigningTemplates);
        Assert.Equal(0, list.Pagination.Page);

        var capturedToken = new CapturedRequest();
        using PdfGateClient tokenClient = CreateClient(capturedToken,
            HttpStatusCode.OK, """{"signingTemplates":[]}""");

        tokenClient.ListSigningTemplates(
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-templates", capturedToken.Path);
    }

    [Fact]
    public void ListSigningTemplates_WithPageOnly_SendsThePage()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, """{"signingTemplates":[]}""");

        client.ListSigningTemplates(
            new ListSigningTemplatesRequest { Page = 3 },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-templates?page=3", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
    }

    [Fact]
    public async Task ListSigningTemplatesAsync_WithLimitOnly_SendsTheLimit()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, """{"signingTemplates":[]}""");

        await client.ListSigningTemplatesAsync(
            new ListSigningTemplatesRequest { Limit = 50 },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-templates?limit=50", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
    }

    [Fact]
    public async Task ListSigningTemplatesAsync_WithPageAndLimit_SendsBoth()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK,
            """{"signingTemplates":[{"id":"tpl_9","name":"Ninth","documents":[]}],"pagination":{"page":2,"limit":1,"totalRecords":9,"totalPages":9}}""");

        PdfGateSigningTemplateList list =
            await client.ListSigningTemplatesAsync(
                new ListSigningTemplatesRequest { Page = 2, Limit = 1 },
                TestContext.Current.CancellationToken);

        Assert.Equal("/signing-templates?page=2&limit=1", captured.Path);
        Assert.Single(list.SigningTemplates);
        Assert.Equal(2, list.Pagination.Page);
        Assert.Equal(1, list.Pagination.Limit);
        Assert.Equal(9, list.Pagination.TotalRecords);
        Assert.Equal(9, list.Pagination.TotalPages);
    }

    [Fact]
    public void GetSigningTemplate_EscapesIdAndReturnsSigningTemplate()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, SigningTemplateBody);

        PdfGateSigningTemplate template = client.GetSigningTemplate(
            new GetSigningTemplateRequest { Id = "tpl/1 2" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl%2F1%202", captured.Path);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Null(captured.Body);
        Assert.Equal("tpl_123", template.Id);
        Assert.Equal(2, template.Version);
    }

    [Fact]
    public async Task GetSigningTemplateAsync_WithMissingAndUnknownFields_DoesNotThrow()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK,
            """{"id":"tpl_123","name":"Acme","brandNewField":{"a":1},"documents":[{"documentId":"tdoc_1","name":"Contract","roles":[{"name":"employee","brandNewField":1,"fields":[{"name":"future","type":"brand_new_type","required":true,"value":null,"brandNewField":[1]}]}]}]}""");

        PdfGateSigningTemplate template = await client.GetSigningTemplateAsync(
            new GetSigningTemplateRequest { Id = "tpl_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl_123", captured.Path);
        Assert.Equal("tpl_123", template.Id);
        Assert.Null(template.Version);
        Assert.Null(template.Metadata);
        Assert.Null(template.CreatedAt);
        Assert.Null(template.UpdatedAt);

        SigningTemplateFieldResponse field =
            template.Documents[0].Roles[0].Fields[0];
        Assert.Equal("future", field.Name);
        Assert.Null(field.Type);
        Assert.True(field.Required);
        Assert.Null(field.Value);
        Assert.Null(field.Options);
    }

    [Fact]
    public async Task GetSigningTemplateAsync_WhenNotFound_ThrowsWithStatusCode()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.NotFound,
            """{"message":"Signing template not found"}""");

        PdfGateException exception =
            await Assert.ThrowsAsync<PdfGateException>(async () =>
                await client.GetSigningTemplateAsync(
                    new GetSigningTemplateRequest { Id = "tpl_missing" },
                    TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }

    [Fact]
    public void UpdateSigningTemplate_SendsAPatchWithOnlyTheGivenFieldsAndNoId()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, SigningTemplateBody);

        PdfGateSigningTemplate template = client.UpdateSigningTemplate(
            new UpdateSigningTemplateRequest
            {
                Id = "tpl_123",
                Name = "Employment contract 2026"
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl_123", captured.Path);
        Assert.Equal("PATCH", captured.Method!.Method);
        Assert.Equal("application/json", captured.MediaType);
        Assert.Equal("""{"name":"Employment contract 2026"}""",
            captured.Body);
        Assert.Equal("tpl_123", template.Id);
        Assert.NotNull(template.UpdatedAt);
    }

    [Fact]
    public async Task UpdateSigningTemplateAsync_SendsTheMetadataAndTheDocumentsWithoutTheId()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, SigningTemplateBody);

        await client.UpdateSigningTemplateAsync(
            new UpdateSigningTemplateRequest
            {
                Id = "tpl/1 2",
                Metadata = new { Department = "hr", Round = "2" },
                Documents =
                [
                    new SigningTemplateDocument
                    {
                        SourceDocumentId = "doc_456",
                        Name = "Contract v2"
                    }
                ]
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl%2F1%202", captured.Path);
        Assert.Equal("PATCH", captured.Method!.Method);
        Assert.Equal("application/json", captured.MediaType);
        Assert.Equal(
            """{"metadata":{"department":"hr","round":"2"},"documents":[{"sourceDocumentId":"doc_456","name":"Contract v2"}]}""",
            captured.Body);
        Assert.DoesNotContain("\"id\"", captured.Body);
    }

    [Fact]
    public void UpdateSigningTemplate_WithNothingToChange_SendsAnEmptyObject()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, SigningTemplateBody);

        client.UpdateSigningTemplate(
            new UpdateSigningTemplateRequest { Id = "tpl_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl_123", captured.Path);
        Assert.Equal("{}", captured.Body);
    }

    [Fact]
    public void DeleteSigningTemplate_SendsDeleteAndAcceptsAnEmptyResponse()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.NoContent, string.Empty);

        client.DeleteSigningTemplate(
            new DeleteSigningTemplateRequest { Id = "tpl_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl_123", captured.Path);
        Assert.Equal(HttpMethod.Delete, captured.Method);
        Assert.Null(captured.Body);
    }

    [Fact]
    public async Task DeleteSigningTemplateAsync_SendsDeleteAndAcceptsAnEmptyResponse()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.NoContent, string.Empty);

        await client.DeleteSigningTemplateAsync(
            new DeleteSigningTemplateRequest { Id = "tpl/1 2" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl%2F1%202", captured.Path);
        Assert.Equal(HttpMethod.Delete, captured.Method);
    }

    [Fact]
    public void CreateSigningTemplateEnvelope_PostsTheEnvelopeWithoutTheIdAndReturnsTheTemplate()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, TemplateEnvelopeBody);

        PdfGateEnvelope envelope = client.CreateSigningTemplateEnvelope(
            new CreateSigningTemplateEnvelopeRequest
            {
                Id = "tpl_123",
                RequesterName = "John Doe",
                Metadata = new { Department = "hr" },
                ExpiresInDays = 30,
                BrandingId = "brd_123",
                RequestSubject = "Please sign {{documentName}}",
                RequestNote = "Hi {{recipientName}}",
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
                    new SigningTemplateEnvelopeDocument
                    {
                        DocumentId = "tdoc_1",
                        Name = "Contract for Anna",
                        Recipients =
                        [
                            new EnvelopeRecipient
                            {
                                Role = "employee",
                                Email = "anna@example.com",
                                Name = "Anna Smith",
                                Embedded = true,
                                SigningOrder = 1,
                                SendSignedCopy = false,
                                ReminderIntervalDays = 2,
                                ReminderAttempts = 3,
                                RequestSubject = "For you only",
                                RequestNote = "A note for one recipient."
                            },
                            new EnvelopeRecipient
                            {
                                Role = "manager",
                                RecipientId = "rcp_123",
                                SigningOrder = 2,
                                AutoSign = true
                            }
                        ]
                    }
                ]
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl_123/envelope", captured.Path);
        Assert.Equal(HttpMethod.Post, captured.Method);
        Assert.Equal("application/json", captured.MediaType);
        Assert.Equal(
            """{"documents":[{"documentId":"tdoc_1","name":"Contract for Anna","recipients":[{"email":"anna@example.com","name":"Anna Smith","embedded":true,"signingOrder":1,"sendSignedCopy":false,"role":"employee","reminderIntervalDays":2,"reminderAttempts":3,"requestSubject":"For you only","requestNote":"A note for one recipient."},{"recipientId":"rcp_123","signingOrder":2,"autoSign":true,"role":"manager"}]}],"requesterName":"John Doe","metadata":{"department":"hr"},"expiresInDays":30,"brandingId":"brd_123","requestSubject":"Please sign {{documentName}}","requestNote":"Hi {{recipientName}}","viewers":[{"email":"legal@example.com","name":"Legal Team"}]}""",
            captured.Body);

        using JsonDocument body = JsonDocument.Parse(captured.Body!);
        Assert.False(body.RootElement.TryGetProperty("id", out _));
        Assert.False(body.RootElement.TryGetProperty("noBranding", out _));

        Assert.Equal("env_123", envelope.Id);
        Assert.Equal(EnvelopeStatus.Created, envelope.Status);
        Assert.NotNull(envelope.Template);
        Assert.Equal("tpl_123", envelope.Template.Id);
        Assert.Equal(3, envelope.Template.Version);
    }

    [Fact]
    public async Task CreateSigningTemplateEnvelopeAsync_WithTheNeededFieldsOnly_LeavesTheRestOut()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, TemplateEnvelopeBody);

        PdfGateEnvelope envelope =
            await client.CreateSigningTemplateEnvelopeAsync(
                new CreateSigningTemplateEnvelopeRequest
                {
                    Id = "tpl/1 2",
                    RequesterName = "John Doe",
                    Documents = [CreateEnvelopeDocument()]
                }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl%2F1%202/envelope",
            captured.Path);
        Assert.Equal(HttpMethod.Post, captured.Method);
        Assert.Equal(
            """{"documents":[{"documentId":"tdoc_1","recipients":[{"email":"anna@example.com","name":"Anna Smith","role":"employee"}]}],"requesterName":"John Doe"}""",
            captured.Body);
        Assert.Equal("tpl_123", envelope.Template!.Id);
    }

    [Fact]
    public void CreateSigningTemplateEnvelope_WithNoBranding_SendsBrandingIdNull()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, TemplateEnvelopeBody);

        client.CreateSigningTemplateEnvelope(
            new CreateSigningTemplateEnvelopeRequest
            {
                Id = "tpl_123",
                RequesterName = "John Doe",
                NoBranding = true,
                Documents = [CreateEnvelopeDocument()]
            }, TestContext.Current.CancellationToken);

        Assert.Equal("/signing-template/tpl_123/envelope", captured.Path);
        Assert.Equal(
            """{"documents":[{"documentId":"tdoc_1","recipients":[{"email":"anna@example.com","name":"Anna Smith","role":"employee"}]}],"requesterName":"John Doe","brandingId":null}""",
            captured.Body);
    }

    [Fact]
    public async Task CreateSigningTemplateEnvelopeAsync_NoBrandingWinsOverBrandingId()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.Created, TemplateEnvelopeBody);

        await client.CreateSigningTemplateEnvelopeAsync(
            new CreateSigningTemplateEnvelopeRequest
            {
                Id = "tpl_123",
                RequesterName = "John Doe",
                BrandingId = "brd_123",
                NoBranding = true,
                RequestSubject = "Please sign",
                Documents = [CreateEnvelopeDocument()]
            }, TestContext.Current.CancellationToken);

        Assert.Equal(
            """{"documents":[{"documentId":"tdoc_1","recipients":[{"email":"anna@example.com","name":"Anna Smith","role":"employee"}]}],"requesterName":"John Doe","brandingId":null,"requestSubject":"Please sign"}""",
            captured.Body);
    }

    [Fact]
    public void GetEnvelope_CreatedFromASigningTemplate_ReturnsTheTemplate()
    {
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, TemplateEnvelopeBody);

        PdfGateEnvelope envelope = client.GetEnvelope(
            new GetEnvelopeRequest { Id = "env_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("/envelope/env_123", captured.Path);
        Assert.Equal("tpl_123", envelope.Template!.Id);
        Assert.Equal(3, envelope.Template.Version);
    }

    [Fact]
    public async Task GetEnvelopeAsync_NotCreatedFromASigningTemplate_HasNoTemplate()
    {
        const string responseBody = """
                                    {
                                      "id": "env_123",
                                      "status": "created",
                                      "documents": [],
                                      "createdAt": "2026-01-01T00:00:00.000Z"
                                    }
                                    """;
        var captured = new CapturedRequest();
        using PdfGateClient client = CreateClient(captured,
            HttpStatusCode.OK, responseBody);

        PdfGateEnvelope envelope = await client.GetEnvelopeAsync(
            new GetEnvelopeRequest { Id = "env_123" },
            TestContext.Current.CancellationToken);

        Assert.Equal("env_123", envelope.Id);
        Assert.Null(envelope.Template);

        var capturedNull = new CapturedRequest();
        using PdfGateClient nullClient = CreateClient(capturedNull,
            HttpStatusCode.OK,
            """{"id":"env_123","status":"created","template":null,"documents":[]}""");

        PdfGateEnvelope nullTemplate = await nullClient.GetEnvelopeAsync(
            new GetEnvelopeRequest { Id = "env_123" },
            TestContext.Current.CancellationToken);

        Assert.Null(nullTemplate.Template);
    }

    private static SigningTemplateEnvelopeDocument CreateEnvelopeDocument()
    {
        return new SigningTemplateEnvelopeDocument
        {
            DocumentId = "tdoc_1",
            Recipients =
            [
                new EnvelopeRecipient
                {
                    Role = "employee",
                    Email = "anna@example.com",
                    Name = "Anna Smith"
                }
            ]
        };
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

        public void Read(HttpRequestMessage request)
        {
            Path = request.RequestUri?.PathAndQuery;
            Method = request.Method;
            MediaType = request.Content?.Headers.ContentType?.MediaType;
            Body = request.Content?.ReadAsStringAsync()
                .GetAwaiter()
                .GetResult();
        }
    }
}
