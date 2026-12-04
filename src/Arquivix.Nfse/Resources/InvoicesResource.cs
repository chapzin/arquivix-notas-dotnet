using System.Text.Json;
using System.Text.Json.Nodes;
using Arquivix.Nfse.Transport;

namespace Arquivix.Nfse;

/// <summary>
/// Invoices: create (idempotent), createBatch, calculate, get, list, iterate, events, pdf, xml,
/// downloadUrl, sendEmail (idempotent), cancel, substitute (idempotent), overview, review.
/// </summary>
public sealed class InvoicesResource
{
    private readonly HttpTransport _http;

    internal InvoicesResource(HttpTransport http) => _http = http;

    /// <summary>
    /// Issues an invoice, or schedules one (<c>POST /v1/invoices</c>), optionally idempotent. With
    /// <c>Options.Type</c> <c>IMMEDIATE</c> (the default) the result has <see cref="InvoiceCreateResult.Invoice"/>;
    /// with <c>SCHEDULE</c> or <c>RECURRING</c> it has <see cref="InvoiceCreateResult.Schedule"/> instead
    /// (the note only exists when the schedule runs; follow it with <c>Schedules.ListRunsAsync</c>).
    /// </summary>
    /// <param name="parameters">The invoice payload.</param>
    /// <param name="idempotencyKey">Sent as the <c>Idempotency-Key</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<Result<InvoiceCreateResult>> CreateAsync(
        InvoiceCreateParams parameters,
        string? idempotencyKey = null,
        CancellationToken ct = default)
    {
        var result = await _http
            .RequestAsync<JsonElement>(
                HttpMethod.Post,
                "/invoices",
                body: parameters,
                idempotencyKey: idempotencyKey,
                ct: ct)
            .ConfigureAwait(false);
        if (result.Error is not null)
        {
            return new Result<InvoiceCreateResult>(default, result.Error);
        }

        if (result.Data.ValueKind != JsonValueKind.Object)
        {
            return new Result<InvoiceCreateResult>(default, null);
        }

        try
        {
            // A schedule is the only answer with `anchor_on`; an invoice never has it.
            var created = result.Data.TryGetProperty("anchor_on", out _)
                ? new InvoiceCreateResult { Schedule = HttpTransport.Deserialize<Schedule>(result.Data) }
                : new InvoiceCreateResult { Invoice = HttpTransport.Deserialize<Invoice>(result.Data) };
            return new Result<InvoiceCreateResult>(created, null);
        }
        catch (JsonException)
        {
            return new Result<InvoiceCreateResult>(default, new ArquivixApiError(202, "invalid_json", "Invalid JSON in response"));
        }
    }

    /// <summary>
    /// Issues 1 to 50 invoices in one call (<c>POST /v1/invoices/batches</c>), for one company or
    /// several. Items are checked one by one: valid ones are saved together, invalid ones come back
    /// <c>rejected</c> and are not saved. Match each result's <c>Index</c> to the item you sent, fix
    /// only the rejected ones and send them again. Set <c>IdempotencyKey</c> on each item; the
    /// <c>Idempotency-Key</c> header is not used by this route.
    /// </summary>
    public Task<Result<InvoiceBatchSummary>> CreateBatchAsync(
        IEnumerable<InvoiceBatchItem> items,
        CancellationToken ct = default)
    {
        var invoices = new JsonArray();
        foreach (var item in items)
        {
            var entry = JsonSerializer.SerializeToNode(item.Invoice, ArquivixJson.Options)!.AsObject();
            if (item.IdempotencyKey is not null)
            {
                entry["idempotencyKey"] = item.IdempotencyKey;
            }

            invoices.Add(entry);
        }

        return _http.RequestAsync<InvoiceBatchSummary>(
            HttpMethod.Post,
            "/invoices/batches",
            body: new JsonObject { ["invoices"] = invoices },
            ct: ct);
    }

    /// <summary>
    /// Estimates the taxes of an invoice without issuing, storing or charging anything
    /// (<c>POST /v1/invoices/calculate</c>). A fiscal gap is not an error: the result has
    /// <c>Status == "blocked"</c> with <c>Blocking</c> and <c>PendingFields</c>.
    /// </summary>
    public Task<Result<InvoiceCalculation>> CalculateAsync(InvoiceCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<InvoiceCalculation>(
            HttpMethod.Post,
            "/invoices/calculate",
            body: parameters,
            ct: ct);

    /// <summary>Fetches an invoice (<c>GET /v1/invoices/{id}</c>).</summary>
    public Task<Result<Invoice>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(
            HttpMethod.Get,
            $"/invoices/{Uri.EscapeDataString(id)}",
            ct: ct);

    /// <summary>Lists invoices (<c>GET /v1/invoices</c>).</summary>
    public Task<Result<Paginated<Invoice>>> ListAsync(InvoiceListParams? parameters = null, CancellationToken ct = default)
    {
        parameters ??= new InvoiceListParams();
        return _http.ListAsync<Invoice>(
            "/invoices",
            HttpTransport.Query(
                ("companyId", parameters.CompanyId),
                ("status", parameters.Status),
                ("from", parameters.From),
                ("to", parameters.To),
                ("externalId", parameters.ExternalId),
                ("customerTaxId", parameters.CustomerTaxId),
                ("type", parameters.Type),
                ("origin", parameters.Origin),
                ("payment", parameters.Payment),
                ("limit", parameters.Limit),
                ("cursor", parameters.Cursor)),
            HttpTransport.MapPlain<Invoice>(),
            ct);
    }

    /// <summary>Walks every page of invoices; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<Invoice>> IterateAsync(InvoiceListParams? parameters = null, CancellationToken ct = default)
    {
        parameters ??= new InvoiceListParams();
        return _http.IterateAsync<Invoice>(
            "/invoices",
            HttpTransport.Query(
                ("companyId", parameters.CompanyId),
                ("status", parameters.Status),
                ("from", parameters.From),
                ("to", parameters.To),
                ("externalId", parameters.ExternalId),
                ("customerTaxId", parameters.CustomerTaxId),
                ("type", parameters.Type),
                ("origin", parameters.Origin),
                ("payment", parameters.Payment),
                ("limit", parameters.Limit),
                ("cursor", parameters.Cursor)),
            HttpTransport.MapPlain<Invoice>(),
            ct);
    }

    /// <summary>Lists an invoice's status events (<c>GET /v1/invoices/{id}/events</c>).</summary>
    public Task<Result<Paginated<InvoiceEvent>>> EventsAsync(
        string id,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync<InvoiceEvent>(
            $"/invoices/{Uri.EscapeDataString(id)}/events",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<InvoiceEvent>(),
            ct);

    /// <summary>Downloads the rendered PDF (<c>GET /v1/invoices/{id}/pdf</c>); <c>layout</c> is the DANFE layout, <c>80mm</c> or <c>a4</c>.</summary>
    public Task<Result<DownloadedFile>> PdfAsync(string id, string? layout = null, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, $"/invoices/{Uri.EscapeDataString(id)}/pdf", query: HttpTransport.Query(("layout", layout)), ct: ct);

    /// <summary>Downloads the raw XML fiscal document (<c>GET /v1/invoices/{id}/xml</c>).</summary>
    public Task<Result<DownloadedFile>> XmlAsync(string id, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, $"/invoices/{Uri.EscapeDataString(id)}/xml", ct: ct);

    /// <summary>Signs an expiring download URL (<c>POST /v1/invoices/{id}/download-url</c>).</summary>
    public Task<Result<InvoiceDownloadUrl>> DownloadUrlAsync(
        string id,
        InvoiceDownloadFormat format,
        CancellationToken ct = default)
        => _http.RequestAsync<InvoiceDownloadUrl>(
            HttpMethod.Post,
            $"/invoices/{Uri.EscapeDataString(id)}/download-url",
            body: new { format = format == InvoiceDownloadFormat.Xml ? InvoiceDownloadFormats.Xml : InvoiceDownloadFormats.Pdf },
            ct: ct);

    /// <summary>
    /// Cancels an invoice (<c>POST /v1/invoices/{id}/cancel</c>). A queued invoice is cancelled at
    /// once (<c>Status == "cancelled"</c>); an authorized one moves to <c>cancelling</c> while the
    /// cancellation is processed, and a processing one stays <c>processing</c> with
    /// <c>CancellationRequestedAt</c> set. Call <see cref="GetAsync"/> later: <c>cancelled</c> when
    /// done, or back to <c>authorized</c> with <c>LastErrorCode</c> when it was rejected.
    /// </summary>
    public Task<Result<Invoice>> CancelAsync(
        string id,
        InvoiceCancelParams parameters,
        CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(
            HttpMethod.Post,
            $"/invoices/{Uri.EscapeDataString(id)}/cancel",
            body: parameters,
            ct: ct);

    /// <summary>
    /// Triggers the invoice email (<c>POST /v1/invoices/{id}/email</c>), optionally idempotent.
    /// <paramref name="email"/> sends it to that address instead of the customer's.
    /// </summary>
    public Task<Result<InvoiceEmailResult>> SendEmailAsync(
        string id,
        string? idempotencyKey = null,
        string? email = null,
        CancellationToken ct = default)
        => _http.RequestAsync<InvoiceEmailResult>(
            HttpMethod.Post,
            $"/invoices/{Uri.EscapeDataString(id)}/email",
            body: email is null ? null : new JsonObject { ["email"] = email },
            idempotencyKey: idempotencyKey,
            ct: ct);

    /// <summary>
    /// Replaces an authorized invoice with a corrected one (<c>POST /v1/invoices/{id}/substitute</c>,
    /// <c>202</c>), optionally idempotent. Only the description (why), <c>Service.Description</c>,
    /// <c>PurchaseOrder</c> and <c>Notes</c> can change. The new invoice has
    /// <see cref="Invoice.SubstitutesInvoiceId"/> set.
    /// </summary>
    public Task<Result<Invoice>> SubstituteAsync(
        string id,
        InvoiceSubstituteParams parameters,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(
            HttpMethod.Post,
            $"/invoices/{Uri.EscapeDataString(id)}/substitute",
            body: parameters,
            idempotencyKey: idempotencyKey,
            ct: ct);

    /// <summary>
    /// Counts and recent invoices for the dashboard (<c>GET /v1/invoices/overview</c>);
    /// <paramref name="period"/> is <c>7d</c> (default) or <c>30d</c>; <paramref name="source"/> is <c>all</c>
    /// (default), <c>arquivix</c> or <c>external</c> (imported NFS-e). The short NF-e and imported lines of
    /// <see cref="InvoiceOverview.RecentInvoices"/> fill only some fields of <see cref="Invoice"/>.
    /// </summary>
    public Task<Result<InvoiceOverview>> OverviewAsync(string? period = null, string? source = null, CancellationToken ct = default)
        => _http.RequestAsync<InvoiceOverview>(
            HttpMethod.Get,
            "/invoices/overview",
            query: HttpTransport.Query(("period", period), ("source", source)),
            ct: ct);

    /// <summary>
    /// Resolves invoices in <c>manual_review</c> (up to 100): <see cref="InvoiceReviewAction.Retry"/> sends
    /// them back to reconciliation, <see cref="InvoiceReviewAction.Discard"/> drops them
    /// (<c>POST /v1/invoices/review</c>, <c>202</c>). Each result is <c>accepted</c> or <c>skipped</c>.
    /// </summary>
    public Task<Result<InvoiceReviewResult>> ReviewAsync(
        InvoiceReviewAction action,
        IEnumerable<string> invoiceIds,
        CancellationToken ct = default)
        => _http.RequestAsync<InvoiceReviewResult>(
            HttpMethod.Post,
            "/invoices/review",
            body: new
            {
                action = action == InvoiceReviewAction.Retry ? "retry" : "discard",
                invoiceIds = invoiceIds.ToArray(),
            },
            ct: ct);

    /// <summary>Issues an NF-e or NFC-e (body with <c>type</c> <c>nfe</c> or <c>nfce</c>). Homologação only for now.</summary>
    public Task<Result<JsonElement>> CreateNfeAsync(object body, string? idempotencyKey = null, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, "/invoices", body: body, idempotencyKey: idempotencyKey, ct: ct);

    /// <summary>Validates a document without issuing it (<c>POST /v1/invoices/validate</c>).</summary>
    public Task<Result<JsonElement>> ValidateAsync(object body, bool? includeXml = null, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, "/invoices/validate", body: body, query: HttpTransport.Query(("includeXml", includeXml is null ? null : includeXml.Value ? "true" : "false")), ct: ct);

    public Task<Result<Invoice>> GetByExternalIdAsync(string externalId, CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(HttpMethod.Get, $"/invoices/external/{Uri.EscapeDataString(externalId)}", ct: ct);

    /// <summary>Sends a rejected NF-e or NFC-e again with a corrected body (<c>PUT /v1/invoices/{id}</c>).</summary>
    public Task<Result<JsonElement>> ResubmitAsync(string id, object body, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Put, $"/invoices/{Uri.EscapeDataString(id)}", body: body, ct: ct);

    /// <summary>Correction letter of an authorized NF-e.</summary>
    public Task<Result<JsonElement>> CorrectAsync(string id, string correction, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(id)}/corrections", body: new JsonObject { ["correction"] = correction }, ct: ct);

    /// <summary>Static Pix of an authorized note (key of the company, no reconciliation); <c>Unavailable</c> says why a note goes without one.</summary>
    public Task<Result<InvoicePix>> PixAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<InvoicePix>(HttpMethod.Get, $"/invoices/{Uri.EscapeDataString(id)}/pix", ct: ct);

    /// <summary>
    /// Sets the due date (<c>YYYY-MM-DD</c>, or null to remove it) and the payment reminder (true, false, or null to
    /// follow the company setting) of one NFS-e (<c>PUT /v1/invoices/{id}/payment-terms</c>). Both keys are always
    /// sent. Errors: 409 <c>ERROR_INVOICE_NOT_PAYABLE</c>, 422 <c>ERROR_PAYMENT_DUE_DATE_INVALID</c>.
    /// </summary>
    public Task<Result<Invoice>> SetPaymentTermsAsync(string id, string? dueDate, bool? reminder, CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(HttpMethod.Put, $"/invoices/{Uri.EscapeDataString(id)}/payment-terms", body: new JsonObject { ["dueDate"] = dueDate, ["reminder"] = reminder }, ct: ct);

    /// <summary>Marks the note paid by hand (<c>PaidAt</c>); nothing is reconciled automatically.</summary>
    public Task<Result<Invoice>> MarkPaidAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(id)}/paid", ct: ct);

    /// <summary>Undoes <see cref="MarkPaidAsync"/>.</summary>
    public Task<Result<Invoice>> UnmarkPaidAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Invoice>(HttpMethod.Delete, $"/invoices/{Uri.EscapeDataString(id)}/paid", ct: ct);

    public Task<Result<JsonElement>> DiscardAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(id)}/discard", ct: ct);

    /// <summary>Asks the SEFAZ again for a document without a final answer.</summary>
    public Task<Result<JsonElement>> SyncAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(id)}/sync", ct: ct);

    public Task<Result<DownloadedFile>> EventXmlAsync(string id, string eventId, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, $"/invoices/{Uri.EscapeDataString(id)}/events/{Uri.EscapeDataString(eventId)}/xml", ct: ct);

    /// <summary>Last number used in each series; <paramref name="type"/> is <c>nfe</c> or <c>nfce</c>.</summary>
    public Task<Result<IReadOnlyList<NfeLastNumber>>> NumberingAsync(string type, string? companyId = null, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<NfeLastNumber>>(HttpMethod.Get, "/invoices/numbering", query: HttpTransport.Query(("type", type), ("companyId", companyId)), ct: ct);

    /// <summary>Ranges of skipped numbers; <paramref name="type"/> is <c>nfe</c> or <c>nfce</c>.</summary>
    public Task<Result<IReadOnlyList<NfeNumberGap>>> NumberGapsAsync(string type, string? companyId = null, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<NfeNumberGap>>(HttpMethod.Get, "/invoices/number-gaps", query: HttpTransport.Query(("type", type), ("companyId", companyId)), ct: ct);

    /// <summary>Inutilizes a range of numbers; safe to retry with the same idempotency key.</summary>
    public Task<Result<JsonElement>> CreateInutilizationAsync(NfeInutilizationParams parameters, string? idempotencyKey = null, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, "/invoices/inutilizations", body: parameters, idempotencyKey: idempotencyKey, ct: ct);

    public Task<Result<Paginated<JsonElement>>> ListInutilizationsAsync(
        string type,
        string? companyId = null,
        string? status = null,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync(
            "/invoices/inutilizations",
            HttpTransport.Query(("type", type), ("companyId", companyId), ("status", status), ("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<JsonElement>(),
            ct);

    public Task<Result<DownloadedFile>> InutilizationXmlAsync(string id, string type, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, $"/invoices/inutilizations/{Uri.EscapeDataString(id)}/xml", query: HttpTransport.Query(("type", type)), ct: ct);
}
