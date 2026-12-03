using Arquivix.Nfse.Transport;

namespace Arquivix.Nfse;

/// <summary>Push devices of the signed-in person. Needs a person's session: an API key answers <c>403 ERROR_USER_REQUIRED</c>.</summary>
public sealed class DevicesResource
{
    private readonly HttpTransport _http;

    internal DevicesResource(HttpTransport http) => _http = http;

    /// <summary>Registers the FCM token of a phone (<c>POST /v1/devices</c>, <c>201</c>).</summary>
    public Task<Result<Device>> RegisterAsync(RegisterDeviceParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<Device>(HttpMethod.Post, "/devices", body: parameters, ct: ct);

    /// <summary>Forgets a device (<c>DELETE /v1/devices/{id}</c>); unknown answers <c>404 ERROR_DEVICE_NOT_FOUND</c>.</summary>
    public Task<Result<DeviceDeleteResult>> DeleteAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<DeviceDeleteResult>(HttpMethod.Delete, $"/devices/{Uri.EscapeDataString(id)}", ct: ct);
}

/// <summary>Push preferences of the signed-in person. Needs a person's session: an API key answers <c>403 ERROR_USER_REQUIRED</c>.</summary>
public sealed class NotificationPreferencesResource
{
    private readonly HttpTransport _http;

    internal NotificationPreferencesResource(HttpTransport http) => _http = http;

    public Task<Result<NotificationPreferences>> GetAsync(CancellationToken ct = default)
        => _http.RequestAsync<NotificationPreferences>(HttpMethod.Get, "/notification-preferences", ct: ct);

    /// <summary>Changes the push notices given; <c>null</c> fields stay as they are.</summary>
    public Task<Result<NotificationPreferences>> UpdateAsync(PushPreferences push, CancellationToken ct = default)
        => _http.RequestAsync<NotificationPreferences>(
            HttpMethod.Put, "/notification-preferences", body: new NotificationPreferences { Push = push }, ct: ct);
}

/// <summary>NFS-e imported read only from the national portal (<c>/v1/external-invoices</c>).</summary>
public sealed class ExternalInvoicesResource
{
    private readonly HttpTransport _http;

    internal ExternalInvoicesResource(HttpTransport http) => _http = http;

    /// <summary>One page, newest first. <paramref name="direction"/> is <c>issued</c> or <c>received</c>.</summary>
    public Task<Result<Paginated<ExternalInvoice>>> ListAsync(
        string? companyId = null,
        string? direction = null,
        int? year = null,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync<ExternalInvoice>(
            "/external-invoices",
            HttpTransport.Query(("company_id", companyId), ("direction", direction), ("year", year), ("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<ExternalInvoice>(),
            ct);

    /// <summary>Walks every page of <see cref="ListAsync"/>; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<ExternalInvoice>> IterateAsync(
        string? companyId = null,
        string? direction = null,
        int? year = null,
        int? limit = null,
        CancellationToken ct = default)
        => _http.IterateAsync<ExternalInvoice>(
            "/external-invoices",
            HttpTransport.Query(("company_id", companyId), ("direction", direction), ("year", year), ("limit", limit)),
            HttpTransport.MapPlain<ExternalInvoice>(),
            ct);

    public Task<Result<ExternalInvoice>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<ExternalInvoice>(HttpMethod.Get, $"/external-invoices/{Uri.EscapeDataString(id)}", ct: ct);
}
