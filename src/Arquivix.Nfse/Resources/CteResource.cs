using System.Text.Json;
using System.Text.Json.Nodes;
using Arquivix.Nfse.Transport;

namespace Arquivix.Nfse;

/// <summary>CT-e (road freight, model 57). Homologação (test) only for now; production is coming soon.</summary>
public sealed class CteResource
{
    private readonly HttpTransport _http;

    internal CteResource(HttpTransport http) => _http = http;

    /// <summary>Whether the carrier is credentialed at the SVRS (<c>GET /v1/cte/readiness</c>).</summary>
    public Task<Result<CteReadiness>> ReadinessAsync(string companyId, CancellationToken ct = default)
        => _http.RequestAsync<CteReadiness>(HttpMethod.Get, "/cte/readiness", query: HttpTransport.Query(("companyId", companyId)), ct: ct);

    /// <summary>Issues a CT-e (<c>POST /v1/cte</c>); safe to retry with the same idempotency key.</summary>
    public Task<Result<JsonElement>> CreateAsync(object body, string? idempotencyKey = null, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, "/cte", body: body, idempotencyKey: idempotencyKey, ct: ct);

    /// <summary>Lists CT-e (<c>GET /v1/cte</c>).</summary>
    public Task<Result<Paginated<JsonElement>>> ListAsync(CteListParams? parameters = null, CancellationToken ct = default)
        => _http.ListAsync("/cte", Query(parameters), HttpTransport.MapPlain<JsonElement>(), ct);

    /// <summary>Walks every page of CT-e; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<JsonElement>> IterateAsync(CteListParams? parameters = null, CancellationToken ct = default)
        => _http.IterateAsync("/cte", Query(parameters), HttpTransport.MapPlain<JsonElement>(), ct);

    public Task<Result<JsonElement>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Get, Path(id), ct: ct);

    /// <summary>Sends a rejected CT-e again with a corrected body (<c>PUT /v1/cte/{id}</c>).</summary>
    public Task<Result<JsonElement>> ResubmitAsync(string id, object body, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Put, Path(id), body: body, ct: ct);

    public Task<Result<JsonElement>> CancelAsync(string id, string justification, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, Path(id) + "/cancel", body: new JsonObject { ["justification"] = justification }, ct: ct);

    /// <summary>Correction letter of an authorized CT-e (<c>POST /v1/cte/{id}/correction</c>).</summary>
    public Task<Result<JsonElement>> CorrectAsync(string id, IReadOnlyList<CteCorrection> corrections, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, Path(id) + "/correction", body: new { corrections }, ct: ct);

    public Task<Result<JsonElement>> DiscardAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, Path(id) + "/discard", ct: ct);

    /// <summary>Asks the SEFAZ again for a CT-e without a final answer.</summary>
    public Task<Result<JsonElement>> SyncAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, Path(id) + "/sync", ct: ct);

    public Task<Result<IReadOnlyList<JsonElement>>> EventsAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<JsonElement>>(HttpMethod.Get, Path(id) + "/events", ct: ct);

    public Task<Result<DownloadedFile>> EventXmlAsync(string id, string eventId, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, $"{Path(id)}/events/{Uri.EscapeDataString(eventId)}/xml", ct: ct);

    public Task<Result<DownloadedFile>> PdfAsync(string id, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, Path(id) + "/pdf", ct: ct);

    public Task<Result<DownloadedFile>> XmlAsync(string id, CancellationToken ct = default)
        => _http.RequestRawAsync(HttpMethod.Get, Path(id) + "/xml", ct: ct);

    private static string Path(string id) => $"/cte/{Uri.EscapeDataString(id)}";

    private static Dictionary<string, string?> Query(CteListParams? p)
    {
        p ??= new CteListParams();
        return HttpTransport.Query(("companyId", p.CompanyId), ("status", p.Status), ("limit", p.Limit), ("cursor", p.Cursor));
    }
}

/// <summary>National service code (cTribNac) suggestions for a description in everyday words.</summary>
/// <summary>E-mail preferences of the account (today, the monthly DAS-MEI reminder).</summary>
public sealed class EmailPreferencesResource
{
    private readonly HttpTransport _http;

    internal EmailPreferencesResource(HttpTransport http) => _http = http;

    public Task<Result<EmailPreferences>> GetAsync(CancellationToken ct = default)
        => _http.RequestAsync<EmailPreferences>(HttpMethod.Get, "/email-preferences", ct: ct);

    public Task<Result<EmailPreferences>> UpdateAsync(bool dasMeiReminder, CancellationToken ct = default)
        => _http.RequestAsync<EmailPreferences>(HttpMethod.Put, "/email-preferences", body: new EmailPreferences(dasMeiReminder), ct: ct);
}

public sealed class ServiceCodesResource
{
    private readonly HttpTransport _http;

    internal ServiceCodesResource(HttpTransport http) => _http = http;

    /// <summary>Suggests national service codes for a description.</summary>
    public Task<Result<ServiceCodeSuggestion>> SuggestAsync(string q, string? companyId = null, CancellationToken ct = default)
        => _http.RequestAsync<ServiceCodeSuggestion>(
            HttpMethod.Get,
            "/service-codes/suggest",
            query: HttpTransport.Query(("q", q), ("company_id", companyId)),
            ct: ct);
}
