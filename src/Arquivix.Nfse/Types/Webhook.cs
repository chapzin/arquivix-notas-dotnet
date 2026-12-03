using System.Text.Json;

namespace Arquivix.Nfse;

/// <summary>The event types a webhook can subscribe to.</summary>
public static class WebhookEvents
{
    public const string InvoiceAuthorized = "nfse.invoice.authorized";
    public const string InvoiceRejected = "nfse.invoice.rejected";
    public const string InvoiceFailed = "nfse.invoice.failed";
    public const string InvoiceReconciliationRequired = "nfse.invoice.reconciliation_required";
    public const string InvoiceManualReview = "nfse.invoice.manual_review";
    public const string InvoiceDocumentsReady = "nfse.invoice.documents_ready";
    public const string InvoiceEmailSent = "nfse.invoice.email_sent";
    public const string InvoiceEmailFailed = "nfse.invoice.email_failed";
    public const string InvoiceFiscalDiscrepancy = "nfse.invoice.fiscal_discrepancy";
    public const string InvoiceCancelled = "nfse.invoice.cancelled";
    public const string InvoiceCancellationRejected = "nfse.invoice.cancellation_rejected";
    public const string InvoiceTakerRejected = "nfse.invoice.taker_rejected";

    public const string NfeDocumentAuthorized = "nfe.document.authorized";
    public const string NfeDocumentRejected = "nfe.document.rejected";
    public const string NfeDocumentDenied = "nfe.document.denied";
    public const string NfeDocumentFailed = "nfe.document.failed";
    public const string NfeDocumentReconciliationRequired = "nfe.document.reconciliation_required";
    public const string NfeDocumentManualReview = "nfe.document.manual_review";
    public const string NfeDocumentDocumentsReady = "nfe.document.documents_ready";
    public const string NfeDocumentEmailSent = "nfe.document.email_sent";
    public const string NfeDocumentEmailFailed = "nfe.document.email_failed";
    public const string NfeDocumentCancelled = "nfe.document.cancelled";
    public const string NfeDocumentCancellationRejected = "nfe.document.cancellation_rejected";
    public const string NfeDocumentCorrected = "nfe.document.corrected";
    public const string NfeInutilizationCompleted = "nfe.inutilization.completed";
    public const string NfeInutilizationRejected = "nfe.inutilization.rejected";
    public const string NfceDocumentAuthorized = "nfce.document.authorized";
    public const string NfceDocumentRejected = "nfce.document.rejected";
    public const string NfceDocumentDenied = "nfce.document.denied";
    public const string NfceDocumentFailed = "nfce.document.failed";
    public const string NfceDocumentReconciliationRequired = "nfce.document.reconciliation_required";
    public const string NfceDocumentManualReview = "nfce.document.manual_review";
    public const string NfceDocumentDocumentsReady = "nfce.document.documents_ready";
    public const string NfceDocumentEmailSent = "nfce.document.email_sent";
    public const string NfceDocumentEmailFailed = "nfce.document.email_failed";
    public const string NfceDocumentCancelled = "nfce.document.cancelled";
    public const string NfceDocumentCancellationRejected = "nfce.document.cancellation_rejected";
    public const string NfceInutilizationCompleted = "nfce.inutilization.completed";
    public const string NfceInutilizationRejected = "nfce.inutilization.rejected";
    public const string NfceContingencyDeadlineNear = "nfce.contingency.deadline_near";
    public const string NfeContingencyEntered = "nfe.contingency.entered";
    public const string NfeContingencyExited = "nfe.contingency.exited";
    public const string CteDocumentAuthorized = "cte.document.authorized";
    public const string CteDocumentRejected = "cte.document.rejected";
    public const string CteDocumentDenied = "cte.document.denied";
    public const string CteDocumentReconciliationRequired = "cte.document.reconciliation_required";
    public const string CteDocumentManualReview = "cte.document.manual_review";
    public const string CteDocumentCancelled = "cte.document.cancelled";
    public const string CteDocumentCancellationRejected = "cte.document.cancellation_rejected";
    public const string CteDocumentCorrected = "cte.document.corrected";
    public const string NfseInvoiceViewed = "nfse.invoice.viewed";

    /// <summary>Only sent by <c>Webhooks.TestAsync</c>; it cannot be subscribed.</summary>
    public const string WebhookTest = "webhook.test";

    /// <summary>All fifty-one subscribable events (NFS-e, NF-e, NFC-e and CT-e).</summary>
    public static IReadOnlyList<string> All { get; } = new[]
    {
        InvoiceAuthorized,
        InvoiceRejected,
        InvoiceFailed,
        InvoiceReconciliationRequired,
        InvoiceManualReview,
        InvoiceDocumentsReady,
        InvoiceEmailSent,
        InvoiceEmailFailed,
        InvoiceFiscalDiscrepancy,
        InvoiceCancelled,
        InvoiceCancellationRejected,
        InvoiceTakerRejected,
        NfeDocumentAuthorized,
        NfeDocumentRejected,
        NfeDocumentDenied,
        NfeDocumentFailed,
        NfeDocumentReconciliationRequired,
        NfeDocumentManualReview,
        NfeDocumentDocumentsReady,
        NfeDocumentEmailSent,
        NfeDocumentEmailFailed,
        NfeDocumentCancelled,
        NfeDocumentCancellationRejected,
        NfeDocumentCorrected,
        NfeInutilizationCompleted,
        NfeInutilizationRejected,
        NfceDocumentAuthorized,
        NfceDocumentRejected,
        NfceDocumentDenied,
        NfceDocumentFailed,
        NfceDocumentReconciliationRequired,
        NfceDocumentManualReview,
        NfceDocumentDocumentsReady,
        NfceDocumentEmailSent,
        NfceDocumentEmailFailed,
        NfceDocumentCancelled,
        NfceDocumentCancellationRejected,
        NfceInutilizationCompleted,
        NfceInutilizationRejected,
        NfceContingencyDeadlineNear,
        NfeContingencyEntered,
        NfeContingencyExited,
        CteDocumentAuthorized,
        CteDocumentRejected,
        CteDocumentDenied,
        CteDocumentReconciliationRequired,
        CteDocumentManualReview,
        CteDocumentCancelled,
        CteDocumentCancellationRejected,
        CteDocumentCorrected,
        NfseInvoiceViewed,
    };
}

/// <summary>A webhook subscription.</summary>
public sealed record Webhook
{
    public string Id { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public IReadOnlyList<string> Events { get; init; } = Array.Empty<string>();
    public bool Active { get; init; }

    /// <summary>
    /// <c>test</c> or <c>live</c>: a webhook created with an API key only receives that key's
    /// environment, and only a key of the same environment lists it.
    /// </summary>
    public string? Environment { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>A webhook subscription with its signing secret (only returned on create).</summary>
public sealed record WebhookWithSecret
{
    public string Id { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public IReadOnlyList<string> Events { get; init; } = Array.Empty<string>();
    public bool Active { get; init; }
    public string? Environment { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
    public string Secret { get; init; } = string.Empty;
}

/// <summary>
/// Body for <c>POST /v1/webhooks</c>. The URL must be public: addresses that resolve to private,
/// loopback, link-local, CGNAT, benchmarking, multicast or NAT64/6to4 ranges are refused when the
/// webhook is registered and when it is delivered.
/// </summary>
public sealed record WebhookCreateParams
{
    public required string Url { get; init; }
    public required IReadOnlyList<string> Events { get; init; }
}

/// <summary>Result of removing a webhook (<c>{ deleted }</c>).</summary>
public sealed record WebhookDeleteResult(bool Deleted);

/// <summary>Result of firing a test event: <c>{ sent: true }</c> or <c>{ sent: false, error, statusCode? }</c>.</summary>
public sealed record WebhookTestResult
{
    public bool Sent { get; init; }
    public string? Error { get; init; }
    public int? StatusCode { get; init; }
}

/// <summary>Result of retrying a delivery (<c>{ retried }</c>).</summary>
public sealed record WebhookRetryResult(bool Retried);

/// <summary>A single delivery attempt record.</summary>
public sealed record WebhookDelivery
{
    public string Id { get; init; } = string.Empty;
    public string TenantId { get; init; } = string.Empty;
    public string WebhookConfigId { get; init; } = string.Empty;
    public string EventType { get; init; } = string.Empty;
    public string Environment { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, JsonElement> Payload { get; init; } = new Dictionary<string, JsonElement>();
    public int? StatusCode { get; init; }
    public string? ResponseBody { get; init; }
    public string? ErrorMessage { get; init; }
    public string Status { get; init; } = string.Empty;
    public int? DurationMs { get; init; }
    public int RetryCount { get; init; }
    public string? NextRetryAt { get; init; }
    public string? LastError { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>Delivery counters for a trailing window.</summary>
public sealed record WebhookDeliveryStats
{
    public int Total { get; init; }
    public int Sent { get; init; }
    public int Failed { get; init; }
    public int Pending { get; init; }
    public int Delayed { get; init; }
}

/// <summary>Filters for <c>GET /v1/webhooks/deliveries</c>.</summary>
public sealed record WebhookDeliveryListParams
{
    public int? Hours { get; init; }
    public string? Environment { get; init; }
    public string? InvoiceId { get; init; }
    public string? DocumentId { get; init; }
    public string? EventType { get; init; }

    /// <summary><c>pending</c>, <c>sent</c>, <c>delayed</c>, <c>failed</c> or <c>manual_retry</c>.</summary>
    public string? Status { get; init; }
    public int? Limit { get; init; }
    public string? Cursor { get; init; }
}
