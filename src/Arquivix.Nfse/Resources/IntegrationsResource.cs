using System.Text.Json.Nodes;
using System.Text.Json;
using Arquivix.Nfse.Transport;

namespace Arquivix.Nfse;

/// <summary>Integration providers (payment and sales platforms Arquivix can connect to).</summary>
public sealed class IntegrationsResource
{
    private readonly HttpTransport _http;

    internal IntegrationsResource(HttpTransport http) => _http = http;

    /// <summary>Lists the providers and the credentials each one needs (<c>GET /v1/integrations/providers</c>).</summary>
    public Task<Result<IReadOnlyList<IntegrationProvider>>> ListProvidersAsync(CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationProvider>>(HttpMethod.Get, "/integrations/providers", ct: ct);
}

/// <summary>
/// Connections between a company and a provider. A connection belongs to the environment of the key that
/// created it, and only a key of the same environment sees it.
/// </summary>
public sealed class IntegrationConnectionsResource
{
    private readonly HttpTransport _http;

    internal IntegrationConnectionsResource(HttpTransport http) => _http = http;

    /// <summary>Lists connections (<c>GET /v1/integrations/connections</c>).</summary>
    public Task<Result<IReadOnlyList<IntegrationConnection>>> ListAsync(CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationConnection>>(HttpMethod.Get, "/integrations/connections", ct: ct);

    /// <summary>Creates a connection in <c>draft</c> state; the secrets generated for it come back only here (<c>POST /v1/integrations/connections</c>).</summary>
    public Task<Result<IntegrationConnectionCreated>> CreateAsync(IntegrationConnectionCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnectionCreated>(HttpMethod.Post, "/integrations/connections", body: parameters, ct: ct);

    /// <summary>Fetches a connection (<c>GET /v1/integrations/connections/{id}</c>).</summary>
    public Task<Result<IntegrationConnection>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(HttpMethod.Get, Path(id), ct: ct);

    /// <summary>
    /// Chooses what a paid sale does (<c>PATCH /v1/integrations/connections/{id}</c>): <c>false</c> marks as paid the
    /// invoice already issued (never issues), <c>true</c> issues an invoice per paid sale. Turning it on in live answers
    /// 409 <c>ERROR_INTEGRATION_ISSUE_ON_PAYMENT_LOCKED</c> (coming soon).
    /// </summary>
    public Task<Result<IntegrationConnection>> UpdateAsync(string id, bool issueOnPayment, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(HttpMethod.Patch, Path(id), body: new { issueOnPayment }, ct: ct);

    /// <summary>Checks the credentials with the provider (<c>POST .../validate</c>).</summary>
    public Task<Result<IntegrationConnection>> ValidateAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(HttpMethod.Post, Path(id) + "/validate", ct: ct);

    /// <summary>Replaces the credentials (<c>PUT .../credentials</c>).</summary>
    public Task<Result<IntegrationConnection>> UpdateCredentialsAsync(
        string id,
        IReadOnlyDictionary<string, string> credentials,
        CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(
            HttpMethod.Put,
            Path(id) + "/credentials",
            body: new { credentials },
            ct: ct);

    /// <summary>Starts issuing invoices for the provider's sales (<c>POST .../activate</c>).</summary>
    public Task<Result<IntegrationConnection>> ActivateAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(HttpMethod.Post, Path(id) + "/activate", ct: ct);

    /// <summary>Pauses the connection (<c>POST .../pause</c>).</summary>
    public Task<Result<IntegrationConnection>> PauseAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(HttpMethod.Post, Path(id) + "/pause", ct: ct);

    /// <summary>Disconnects (<c>POST .../disconnect</c>).</summary>
    public Task<Result<IntegrationConnection>> DisconnectAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationConnection>(HttpMethod.Post, Path(id) + "/disconnect", ct: ct);

    /// <summary>Lists the issuing rules (<c>GET .../rules</c>).</summary>
    public Task<Result<IReadOnlyList<IntegrationRule>>> ListRulesAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationRule>>(HttpMethod.Get, Path(id) + "/rules", ct: ct);

    /// <summary>Replaces all the issuing rules (<c>PUT .../rules</c>).</summary>
    public Task<Result<IReadOnlyList<IntegrationRule>>> ReplaceRulesAsync(
        string id,
        IEnumerable<IntegrationRuleInput> rules,
        CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationRule>>(
            HttpMethod.Put,
            Path(id) + "/rules",
            body: new { rules = rules.ToArray() },
            ct: ct);

    /// <summary>Lists the latest webhook events received (<c>GET .../events</c>); <paramref name="limit"/> is 1 to 100 (50 by default).</summary>
    public Task<Result<IReadOnlyList<IntegrationEvent>>> ListEventsAsync(string id, int? limit = null, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationEvent>>(
            HttpMethod.Get,
            Path(id) + "/events",
            query: HttpTransport.Query(("limit", limit)),
            ct: ct);

    /// <summary>Lists the latest operations (<c>GET .../operations</c>); <paramref name="limit"/> is 1 to 100 (50 by default).</summary>
    public Task<Result<IReadOnlyList<IntegrationOperation>>> ListOperationsAsync(string id, int? limit = null, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationOperation>>(
            HttpMethod.Get,
            Path(id) + "/operations",
            query: HttpTransport.Query(("limit", limit)),
            ct: ct);

    private static string Path(string id) => $"/integrations/connections/{Uri.EscapeDataString(id)}";
}

/// <summary>Operations received from providers: complete the customer, retry.</summary>
public sealed class IntegrationOperationsResource
{
    private readonly HttpTransport _http;

    internal IntegrationOperationsResource(HttpTransport http) => _http = http;

    /// <summary>Completes the customer of a blocked operation (<c>PATCH /v1/integrations/operations/{id}/customer</c>).</summary>
    public Task<Result<IntegrationOperation>> CompleteCustomerAsync(
        string id,
        IntegrationCustomerParams parameters,
        CancellationToken ct = default)
        => _http.RequestAsync<IntegrationOperation>(
            HttpMethod.Patch,
            $"/integrations/operations/{Uri.EscapeDataString(id)}/customer",
            body: parameters,
            ct: ct);

    /// <summary>
    /// Says which invoice an <c>ambiguous</c> or <c>unmatched</c> payment is for and marks it as paid
    /// (<c>POST /v1/integrations/operations/{id}/match</c>).
    /// </summary>
    public Task<Result<IntegrationOperation>> MatchPaymentAsync(string id, string invoiceId, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationOperation>(
            HttpMethod.Post,
            $"/integrations/operations/{Uri.EscapeDataString(id)}/match",
            body: new { invoiceId },
            ct: ct);

    /// <summary>Retries an operation that needs attention; a payment looks for its invoice again (<c>POST /v1/integrations/operations/{id}/retry</c>).</summary>
    public Task<Result<IntegrationOperationRetry>> RetryAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IntegrationOperationRetry>(
            HttpMethod.Post,
            $"/integrations/operations/{Uri.EscapeDataString(id)}/retry",
            ct: ct);

    /// <summary>Operations waiting for an action (<c>GET /v1/integrations/operations</c>).</summary>
    public Task<Result<IReadOnlyList<JsonElement>>> ListPendingAsync(string? environment = null, int? limit = null, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<JsonElement>>(HttpMethod.Get, "/integrations/operations", query: HttpTransport.Query(("environment", environment), ("limit", limit)), ct: ct);

    public Task<Result<JsonElement>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Get, $"/integrations/operations/{Uri.EscapeDataString(id)}", ct: ct);

    /// <summary>Ignores an operation; the reason is required.</summary>
    public Task<Result<JsonElement>> IgnoreAsync(string id, string reason, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, $"/integrations/operations/{Uri.EscapeDataString(id)}/ignore", body: new JsonObject { ["reason"] = reason }, ct: ct);

    /// <summary>Resolves an operation with optional <c>customer</c>, <c>sendEmail</c> and <c>service</c>.</summary>
    public Task<Result<JsonElement>> ResolveAsync(string id, object? body = null, CancellationToken ct = default)
        => _http.RequestAsync<JsonElement>(HttpMethod.Post, $"/integrations/operations/{Uri.EscapeDataString(id)}/resolve", body: body ?? new JsonObject(), ct: ct);
}

/// <summary>Payments from connected platforms that marked no invoice as paid.</summary>
public sealed class IntegrationPaymentsResource
{
    private readonly HttpTransport _http;

    internal IntegrationPaymentsResource(HttpTransport http) => _http = http;

    /// <summary>
    /// Payments whose <c>PaymentMatch</c> is <c>ambiguous</c> (see <c>Candidates</c>) or <c>unmatched</c>, newest first
    /// (<c>GET /v1/integrations/payments/unmatched</c>); <paramref name="limit"/> is 1 to 100 (50 by default).
    /// </summary>
    public Task<Result<IReadOnlyList<IntegrationUnmatchedPayment>>> ListUnmatchedAsync(
        string? environment = null,
        int? limit = null,
        CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<IntegrationUnmatchedPayment>>(
            HttpMethod.Get,
            "/integrations/payments/unmatched",
            query: HttpTransport.Query(("environment", environment), ("limit", limit)),
            ct: ct);
}
