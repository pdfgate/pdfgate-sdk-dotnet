using System.Net;

using PdfGate.net;
using PdfGate.net.Models;

using Xunit;

namespace PdfGate.net.AcceptanceTests;

/// <summary>
///     Acceptance tests for the signing template endpoints and for the
///     template of an envelope against the live API.
/// </summary>
[Collection(AcceptanceTestCollection.Name)]
public sealed class SigningTemplateAcceptanceTests
{
    private readonly PdfGateClientFixture _clientFixture;

    /// <summary>
    ///     Initializes the test class with the shared acceptance fixture.
    /// </summary>
    public SigningTemplateAcceptanceTests(PdfGateClientFixture clientFixture)
    {
        _clientFixture = clientFixture;
    }

    /// <summary>
    ///     Runs the nine signing template checks in order on one signing
    ///     template: create from a document with two roles, refuse a source
    ///     document that does not exist, get and list, rename and replace the
    ///     metadata, refuse an update with nothing to change, create an
    ///     envelope from the template, refuse a role that has no recipient,
    ///     replace the documents, and delete. The envelope is never sent and
    ///     its recipients are embedded, so no emails are delivered.
    /// </summary>
    [Fact]
    public async Task SigningTemplate_FullLifecycleWithEnvelope()
    {
        PdfGateClient client = _clientFixture.GetClientOrSkip();
        CancellationToken cancellationToken =
            TestContext.Current.CancellationToken;
        var stamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var sourceDocuments = new List<PdfGateDocumentResponse>();
        var envelopes = new List<PdfGateEnvelope>();
        PdfGateSigningTemplate? template = null;
        var templateDeleted = false;

        try
        {
            // 1. CreateSigningTemplate copies the document and returns its roles and fields.
            PdfGateDocumentResponse source = await client.GeneratePdfAsync(
                new GeneratePdfRequest
                {
                    Html = SourceHtml("Contract"),
                    EnableFormFields = true
                }, cancellationToken);
            sourceDocuments.Add(source);

            template = await client.CreateSigningTemplateAsync(
                new CreateSigningTemplateRequest
                {
                    Name = ".NET SDK Acceptance",
                    Documents =
                    [
                        new SigningTemplateDocument
                        {
                            SourceDocumentId = source.Id,
                            Name = "Contract"
                        }
                    ],
                    Metadata = new { source = "dotnet-sdk-acceptance" }
                }, cancellationToken);

            Assert.False(string.IsNullOrEmpty(template.Id));
            Assert.Equal(".NET SDK Acceptance", template.Name);
            Assert.Null(template.Version);
            Assert.Null(template.UpdatedAt);
            Assert.Equal("dotnet-sdk-acceptance",
                template.Metadata!.Value.GetProperty("source").GetString());
            Assert.NotNull(template.CreatedAt);

            SigningTemplateDocumentResponse templateDocument =
                Assert.Single(template.Documents);
            Assert.Equal("Contract", templateDocument.Name);
            Assert.False(string.IsNullOrEmpty(templateDocument.DocumentId));
            Assert.NotEqual(source.Id, templateDocument.DocumentId);
            Assert.Equal(["employee", "manager"],
                templateDocument.Roles.Select(role => role.Name).ToArray());

            IReadOnlyList<SigningTemplateFieldResponse> employeeFields =
                templateDocument.Roles[0].Fields;
            Assert.Equal(["employee_name", "employee_signature"],
                employeeFields.Select(field => field.Name).ToArray());
            Assert.Equal(DocumentFieldType.Text, employeeFields[0].Type);
            Assert.Equal(DocumentFieldType.Signature,
                employeeFields[1].Type);
            Assert.True(employeeFields[0].Required);
            Assert.Equal(1, employeeFields[0].Page);

            SigningTemplateFieldResponse managerField =
                Assert.Single(templateDocument.Roles[1].Fields);
            Assert.Equal("manager_signature", managerField.Name);
            Assert.Equal(DocumentFieldType.Signature, managerField.Type);
            Passed(1);

            // 2. CreateSigningTemplate refuses a source document that does not exist.
            PdfGateException missingSource =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.CreateSigningTemplateAsync(
                        new CreateSigningTemplateRequest
                        {
                            Name = ".NET SDK Acceptance Missing",
                            Documents =
                            [
                                new SigningTemplateDocument
                                {
                                    SourceDocumentId =
                                        "000000000000000000000000",
                                    Name = "Contract"
                                }
                            ]
                        }, cancellationToken));
            Assert.Equal(HttpStatusCode.NotFound, missingSource.StatusCode);
            Passed(2);

            // 3. GetSigningTemplate and ListSigningTemplates return the signing template.
            PdfGateSigningTemplate fetched = client.GetSigningTemplate(
                new GetSigningTemplateRequest { Id = template.Id },
                cancellationToken);
            Assert.Equal(template.Id, fetched.Id);
            Assert.Equal(templateDocument.DocumentId,
                fetched.Documents[0].DocumentId);

            PdfGateSigningTemplateList list =
                await client.ListSigningTemplatesAsync(cancellationToken);
            Assert.Contains(list.SigningTemplates,
                item => item.Id == template.Id);
            Assert.Equal(1, list.Pagination.Page);
            Assert.Equal(20, list.Pagination.Limit);
            Assert.True(list.Pagination.TotalRecords >= 1);
            Assert.True(list.Pagination.TotalPages >= 1);

            PdfGateSigningTemplateList firstOnly =
                client.ListSigningTemplates(
                    new ListSigningTemplatesRequest { Page = 1, Limit = 1 },
                    cancellationToken);
            Assert.Single(firstOnly.SigningTemplates);
            Assert.Equal(template.Id, firstOnly.SigningTemplates[0].Id);
            Assert.Equal(1, firstOnly.Pagination.Page);
            Assert.Equal(1, firstOnly.Pagination.Limit);
            Passed(3);

            // 4. UpdateSigningTemplate changes the name and the metadata and keeps the documents.
            PdfGateSigningTemplate renamed =
                await client.UpdateSigningTemplateAsync(
                    new UpdateSigningTemplateRequest
                    {
                        Id = template.Id,
                        Name = ".NET SDK Acceptance Renamed",
                        Metadata = new
                        {
                            source = "dotnet-sdk-acceptance",
                            round = "2"
                        }
                    }, cancellationToken);

            Assert.Equal(".NET SDK Acceptance Renamed", renamed.Name);
            Assert.Equal("dotnet-sdk-acceptance",
                renamed.Metadata!.Value.GetProperty("source").GetString());
            Assert.Equal("2",
                renamed.Metadata!.Value.GetProperty("round").GetString());
            Assert.Equal(templateDocument.DocumentId,
                renamed.Documents[0].DocumentId);
            Assert.NotNull(renamed.UpdatedAt);
            Passed(4);

            // 5. UpdateSigningTemplate refuses a request without a field to change.
            PdfGateException nothingToChange =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.UpdateSigningTemplateAsync(
                        new UpdateSigningTemplateRequest { Id = template.Id },
                        cancellationToken));
            Assert.Equal(HttpStatusCode.BadRequest,
                nothingToChange.StatusCode);
            Passed(5);

            // 6. CreateSigningTemplateEnvelope creates an unsent envelope with the template id and version 1.
            PdfGateEnvelope envelope =
                await client.CreateSigningTemplateEnvelopeAsync(
                    new CreateSigningTemplateEnvelopeRequest
                    {
                        Id = template.Id,
                        RequesterName = "SDK Acceptance Tests",
                        Metadata = new { source = "dotnet-sdk-acceptance" },
                        Documents =
                        [
                            new SigningTemplateEnvelopeDocument
                            {
                                DocumentId = templateDocument.DocumentId,
                                Recipients =
                                [
                                    new EnvelopeRecipient
                                    {
                                        Role = "employee",
                                        Email =
                                            $"dotnet-template-employee-{stamp}@example.com",
                                        Name = "Anna Smith",
                                        Embedded = true
                                    },
                                    new EnvelopeRecipient
                                    {
                                        Role = "manager",
                                        Email =
                                            $"dotnet-template-manager-{stamp}@example.com",
                                        Name = "John Doe",
                                        Embedded = true
                                    }
                                ]
                            }
                        ]
                    }, cancellationToken);
            envelopes.Add(envelope);

            Assert.Equal(EnvelopeStatus.Created, envelope.Status);
            Assert.NotNull(envelope.Template);
            Assert.Equal(template.Id, envelope.Template.Id);
            Assert.Equal(1, envelope.Template.Version);
            EnvelopeDocumentResponse envelopeDocument =
                Assert.Single(envelope.Documents);
            Assert.NotEqual(templateDocument.DocumentId,
                envelopeDocument.SourceDocumentId);
            Assert.Equal(2, envelopeDocument.Recipients.Count);
            Assert.All(envelopeDocument.Recipients,
                recipient => Assert.True(recipient.Embedded));

            PdfGateEnvelope fetchedEnvelope = await client.GetEnvelopeAsync(
                new GetEnvelopeRequest { Id = envelope.Id },
                cancellationToken);
            Assert.Equal(template.Id, fetchedEnvelope.Template!.Id);
            Assert.Equal(1, fetchedEnvelope.Template.Version);

            PdfGateSigningTemplate usedTemplate =
                await client.GetSigningTemplateAsync(
                    new GetSigningTemplateRequest { Id = template.Id },
                    cancellationToken);
            Assert.Equal(1, usedTemplate.Version);
            Passed(6);

            // 7. CreateSigningTemplateEnvelope refuses a role that has no recipient.
            PdfGateException missingRole =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                {
                    // An envelope that is created against the expectation
                    // is kept for the cleanup.
                    envelopes.Add(
                        await client.CreateSigningTemplateEnvelopeAsync(
                            new CreateSigningTemplateEnvelopeRequest
                            {
                                Id = template.Id,
                                RequesterName = "SDK Acceptance Tests",
                                Documents =
                                [
                                    new SigningTemplateEnvelopeDocument
                                    {
                                        DocumentId =
                                            templateDocument.DocumentId,
                                        Recipients =
                                        [
                                            new EnvelopeRecipient
                                            {
                                                Role = "employee",
                                                Email =
                                                    $"dotnet-template-refused-{stamp}@example.com",
                                                Name = "Anna Smith",
                                                Embedded = true
                                            }
                                        ]
                                    }
                                ]
                            }, cancellationToken));
                });
            Assert.Equal(HttpStatusCode.BadRequest, missingRole.StatusCode);
            Passed(7);

            // 8. UpdateSigningTemplate replaces the documents with new copies.
            PdfGateDocumentResponse secondSource =
                await client.GeneratePdfAsync(
                    new GeneratePdfRequest
                    {
                        Html = SourceHtml("Contract, second edition"),
                        EnableFormFields = true
                    }, cancellationToken);
            sourceDocuments.Add(secondSource);

            PdfGateSigningTemplate replaced = client.UpdateSigningTemplate(
                new UpdateSigningTemplateRequest
                {
                    Id = template.Id,
                    Documents =
                    [
                        new SigningTemplateDocument
                        {
                            SourceDocumentId = secondSource.Id,
                            Name = "Contract v2"
                        }
                    ]
                }, cancellationToken);

            SigningTemplateDocumentResponse replacedDocument =
                Assert.Single(replaced.Documents);
            Assert.Equal("Contract v2", replacedDocument.Name);
            Assert.NotEqual(templateDocument.DocumentId,
                replacedDocument.DocumentId);
            // The version only moves when an envelope is created from the
            // new state.
            Assert.Equal(1, replaced.Version);
            Assert.Equal(".NET SDK Acceptance Renamed", replaced.Name);

            PdfGateEnvelope unchangedEnvelope = await client.GetEnvelopeAsync(
                new GetEnvelopeRequest { Id = envelope.Id },
                cancellationToken);
            Assert.Equal(template.Id, unchangedEnvelope.Template!.Id);
            Assert.Equal(1, unchangedEnvelope.Template.Version);
            Passed(8);

            // 9. DeleteSigningTemplate removes the signing template and keeps the envelope.
            await client.DeleteSigningTemplateAsync(
                new DeleteSigningTemplateRequest { Id = template.Id },
                cancellationToken);
            templateDeleted = true;

            PdfGateException deleted =
                await Assert.ThrowsAsync<PdfGateException>(async () =>
                    await client.GetSigningTemplateAsync(
                        new GetSigningTemplateRequest { Id = template.Id },
                        cancellationToken));
            Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);

            PdfGateEnvelope keptEnvelope = await client.GetEnvelopeAsync(
                new GetEnvelopeRequest { Id = envelope.Id },
                cancellationToken);
            Assert.Equal(template.Id, keptEnvelope.Template!.Id);
            Assert.Equal(1, keptEnvelope.Template.Version);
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

                await CleanUp($"envelope {envelope.Id}", () =>
                    client.DeleteEnvelopeAsync(new DeleteEnvelopeRequest
                    {
                        Id = envelope.Id
                    }, CancellationToken.None));

                IEnumerable<string> recipientIds = envelope.Documents
                    .SelectMany(document => document.Recipients)
                    .Select(recipient => recipient.RecipientId)
                    .OfType<string>()
                    .Distinct();
                foreach (var recipientId in recipientIds)
                {
                    await CleanUp($"recipient {recipientId}", () =>
                        client.DeleteRecipientAsync(
                            new DeleteRecipientRequest { Id = recipientId },
                            CancellationToken.None));
                }
            }

            if (template is not null && !templateDeleted)
            {
                var templateId = template.Id;
                await CleanUp($"signing template {templateId}", () =>
                    client.DeleteSigningTemplateAsync(
                        new DeleteSigningTemplateRequest { Id = templateId },
                        CancellationToken.None));
            }

            foreach (PdfGateDocumentResponse document in sourceDocuments)
            {
                await CleanUp($"source document {document.Id}", () =>
                    client.DeleteDocumentAsync(
                        new DeleteDocumentRequest
                        {
                            DocumentId = document.Id
                        }, CancellationToken.None));
            }
        }
    }

    private static string SourceHtml(string title)
    {
        return
            $"""
             <html>
             <body style="font-family: Arial, sans-serif; padding: 40px;">
               <h2>{title}</h2>
               <div style="margin-top: 30px;">
                 <label>Full name</label><br />
                 <input type="text" name="employee_name" pdfgate-role="employee" style="width: 300px; height: 30px;" />
               </div>
               <div style="margin-top: 30px;">
                 <label>Employee signature</label><br />
                 <pdfgate-signature-field name="employee_signature" pdfgate-role="employee" style="width: 200px; height: 60px;"></pdfgate-signature-field>
               </div>
               <div style="margin-top: 30px;">
                 <label>Manager signature</label><br />
                 <pdfgate-signature-field name="manager_signature" pdfgate-role="manager" style="width: 200px; height: 60px;"></pdfgate-signature-field>
               </div>
             </body>
             </html>
             """;
    }

    private static async Task CleanUp(string what, Func<Task> delete)
    {
        try
        {
            await delete();
        }
        catch (PdfGateException exception)
        {
            // Cleanup is best effort. What stays behind is written to the
            // test output.
            TestContext.Current.TestOutputHelper?.WriteLine(
                $"Cleanup left {what} behind ({exception.StatusCode}).");
        }
    }

    private static void Passed(int check)
    {
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"Signing template check {check} of 9 passed.");
    }
}
