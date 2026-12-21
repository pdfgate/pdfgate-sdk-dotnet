namespace PdfGate.net.Models;

/// <summary>
///     Request payload used for the change envelope recipient endpoint.
/// </summary>
public sealed record ChangeEnvelopeRecipientRequest
{
    /// <summary>
    ///     Identifier of the envelope. The envelope must be in created or
    ///     in_progress status.
    /// </summary>
    public required string Id
    {
        get;
        init;
    }

    /// <summary>
    ///     Identifier of the recipient to replace, as returned in the
    ///     envelope's recipients.
    /// </summary>
    public required string RecipientId
    {
        get;
        init;
    }

    /// <summary>
    ///     Optional source document identifier of each envelope document to
    ///     change the recipient on. When omitted, every document the
    ///     recipient has not signed is changed.
    /// </summary>
    public IReadOnlyList<string>? DocumentIds
    {
        get;
        init;
    }

    /// <summary>
    ///     Identifier of the recipient who takes the place. Must be different
    ///     from <see cref="RecipientId" />.
    /// </summary>
    public required string NewRecipientId
    {
        get;
        init;
    }
}
