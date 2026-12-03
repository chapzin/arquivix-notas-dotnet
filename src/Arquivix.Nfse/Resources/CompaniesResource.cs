using System.Text.Json.Nodes;
using System.Text.Json;
using Arquivix.Nfse.Transport;

namespace Arquivix.Nfse;

/// <summary>Companies: create, list, iterate, get, update, remove.</summary>
public sealed class CompaniesResource
{
    private readonly HttpTransport _http;

    internal CompaniesResource(HttpTransport http) => _http = http;

    /// <summary>Creates a company (<c>POST /v1/companies</c>).</summary>
    public Task<Result<Company>> CreateAsync(CompanyCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<Company>(HttpMethod.Post, "/companies", body: parameters, ct: ct);

    /// <summary>Lists companies (<c>GET /v1/companies</c>).</summary>
    public Task<Result<Paginated<Company>>> ListAsync(int? limit = null, string? cursor = null, CancellationToken ct = default)
        => _http.ListAsync<Company>(
            "/companies",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Company>(),
            ct);

    /// <summary>Walks every page of companies; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<Company>> IterateAsync(int? limit = null, string? cursor = null, CancellationToken ct = default)
        => _http.IterateAsync<Company>(
            "/companies",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Company>(),
            ct);

    /// <summary>Fetches one company (<c>GET /v1/companies/{id}</c>).</summary>
    public Task<Result<Company>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Company>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}", ct: ct);

    /// <summary>
    /// Updates a company (<c>PATCH /v1/companies/{id}</c>). Unset fields are omitted;
    /// assign <c>null</c> to <see cref="Optional{T}"/> fields to clear them server-side.
    /// </summary>
    public Task<Result<Company>> UpdateAsync(string id, CompanyUpdateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<Company>(HttpMethod.Patch, $"/companies/{Uri.EscapeDataString(id)}", body: parameters.ToJson(), ct: ct);

    /// <summary>Soft-deletes a company (<c>DELETE /v1/companies/{id}</c>).</summary>
    public async Task<Result<bool>> RemoveAsync(string id, CancellationToken ct = default)
    {
        var result = await _http
            .RequestAsync<JsonElement>(HttpMethod.Delete, $"/companies/{Uri.EscapeDataString(id)}", ct: ct)
            .ConfigureAwait(false);
        return result.Error is null
            ? new Result<bool>(true, null)
            : new Result<bool>(false, result.Error);
    }

    /// <summary>Revenue of the year against the MEI or Simples Nacional limit (<c>GET /v1/companies/{id}/revenue-summary</c>).</summary>
    /// <summary>Pix key of the company; <c>Data</c> is null when it has none.</summary>
    public Task<Result<PixKey?>> GetPixKeyAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<PixKey?>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}/pix-key", ct: ct);

    /// <summary>
    /// Saves the key printed on the notes as a static Pix (no automatic reconciliation). A key that is not the CNPJ
    /// of the company needs <c>DeclaredByOwner = true</c>.
    /// </summary>
    public Task<Result<PixKey>> SetPixKeyAsync(string id, SetPixKeyParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<PixKey>(HttpMethod.Put, $"/companies/{Uri.EscapeDataString(id)}/pix-key", body: parameters, ct: ct);

    /// <summary>Removes the Pix key; the notes stop carrying the Pix code.</summary>
    public Task<Result<JsonElement>> DeletePixKeyAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Delete, $"/companies/{Uri.EscapeDataString(id)}/pix-key", ct: ct);

    /// <summary>
    /// Year revenue against the MEI or Simples limit. <paramref name="origem"/> <c>todas</c> (default),
    /// <c>arquivix</c> or <c>externa</c> filters the months; the limit always counts every origin.
    /// </summary>
    public Task<Result<RevenueSummary>> RevenueSummaryAsync(string id, int? year = null, string? origem = null, CancellationToken ct = default)
        => _http.RequestAsync<RevenueSummary>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}/revenue-summary", query: HttpTransport.Query(("year", year), ("origem", origem)), ct: ct);

    /// <summary>Payment reminder of the company (<c>GET /v1/companies/{id}/payment-reminder</c>).</summary>
    public Task<Result<PaymentReminder>> GetPaymentReminderAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<PaymentReminder>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}/payment-reminder", ct: ct);

    /// <summary>
    /// Turns the payment reminder on or off and sets its options (<c>PUT /v1/companies/{id}/payment-reminder</c>).
    /// Invalid values answer <c>422</c> <see cref="PaymentReminderErrorCodes.DaysInvalid"/> or
    /// <see cref="PaymentReminderErrorCodes.ReplyToInvalid"/>.
    /// </summary>
    public Task<Result<PaymentReminder>> SetPaymentReminderAsync(string id, SetPaymentReminderParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<PaymentReminder>(HttpMethod.Put, $"/companies/{Uri.EscapeDataString(id)}/payment-reminder", body: parameters.ToJson(), ct: ct);

    /// <summary>NF-e and NFC-e settings; <paramref name="check"/> <c>sefaz</c> asks the SEFAZ again.</summary>
    public Task<Result<JsonElement>> GetNfeSettingsAsync(string id, string? check = null, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}/nfe-settings", query: HttpTransport.Query(("check", check)), ct: ct);

    /// <summary>Saves the NF-e and NFC-e settings (<c>PUT /v1/companies/{id}/nfe-settings</c>).</summary>
    public Task<Result<JsonElement>> UpdateNfeSettingsAsync(string id, object settings, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Put, $"/companies/{Uri.EscapeDataString(id)}/nfe-settings", body: settings, ct: ct);
}
