using System.Text.Json.Serialization;

namespace Arquivix.Nfse;

/// <summary>
/// Payment reminder of a company (<c>/v1/companies/{id}/payment-reminder</c>): the customer of each NFS-e issued after
/// <see cref="EnabledAt"/> gets at most <see cref="MaxReminders"/> (2) e-mails with the Pix of the note while it is
/// unpaid. Off by default. <see cref="ReplyTo"/> <c>null</c> uses the e-mail of the account owner.
/// </summary>
public sealed record PaymentReminder
{
    public bool Enabled { get; init; }
    public int DaysAfterIssue { get; init; }
    public int MaxReminders { get; init; }
    public string? ReplyTo { get; init; }
    public string? EnabledAt { get; init; }
    public string? UpdatedAt { get; init; }
}

/// <summary>
/// Body of <c>Companies.SetPaymentReminderAsync</c>. Unset fields are omitted; <see cref="DaysAfterIssue"/> goes from
/// 1 to 30; an explicit <c>null</c> <see cref="ReplyTo"/> goes back to the owner's e-mail.
/// </summary>
public sealed record SetPaymentReminderParams
{
    public bool? Enabled { get; init; }
    public int? DaysAfterIssue { get; init; }
    public Optional<string> ReplyTo { get; init; }

    internal System.Text.Json.Nodes.JsonObject ToJson()
    {
        var body = new System.Text.Json.Nodes.JsonObject();
        if (Enabled is not null)
        {
            body["enabled"] = Enabled.Value;
        }

        if (DaysAfterIssue is not null)
        {
            body["daysAfterIssue"] = DaysAfterIssue.Value;
        }

        if (ReplyTo.IsSet)
        {
            body["replyTo"] = ReplyTo.Value;
        }

        return body;
    }
}

/// <summary>Error codes of the payment reminder.</summary>
public static class PaymentReminderErrorCodes
{
    public const string DaysInvalid = "ERROR_PAYMENT_REMINDER_DAYS_INVALID";
    public const string ReplyToInvalid = "ERROR_PAYMENT_REMINDER_REPLY_TO_INVALID";
}

/// <summary>Error codes of <c>Invoices.SetPaymentTermsAsync</c>.</summary>
public static class PaymentTermsErrorCodes
{
    /// <summary>409: the note is not an authorized NFS-e, or it is already paid.</summary>
    public const string InvoiceNotPayable = "ERROR_INVOICE_NOT_PAYABLE";

    /// <summary>422: the due date is before the issue or more than 366 days after it.</summary>
    public const string DueDateInvalid = "ERROR_PAYMENT_DUE_DATE_INVALID";
}

/// <summary>Error codes of the push devices and notification preferences.</summary>
public static class PushErrorCodes
{
    public const string DeviceNotFound = "ERROR_DEVICE_NOT_FOUND";

    /// <summary>The route needs a person's session; an API key cannot use it.</summary>
    public const string UserRequired = "ERROR_USER_REQUIRED";
}

/// <summary>Error codes of the imported NFS-e.</summary>
public static class ExternalInvoiceErrorCodes
{
    public const string ReadOnly = "ERROR_EXTERNAL_INVOICE_READ_ONLY";
}

/// <summary>Platforms accepted by <c>POST /v1/devices</c>.</summary>
public static class DevicePlatforms
{
    public const string Android = "android";
    public const string Ios = "ios";
}

/// <summary>Body of <c>Devices.RegisterAsync</c>: the FCM registration token (never shown back) and the platform.</summary>
public sealed record RegisterDeviceParams(string Token, string Platform);

/// <summary>A push device of the signed-in person; the token is never returned.</summary>
public sealed record Device
{
    public string Id { get; init; } = string.Empty;
    public string Platform { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>Answer of <c>DELETE /v1/devices/{id}</c>.</summary>
public sealed record DeviceDeleteResult(bool Deleted);

/// <summary>Push notices a person gets. In an update, <c>null</c> fields are not sent and stay as they are.</summary>
public sealed record PushPreferences
{
    public bool? InvoiceAuthorized { get; init; }
    public bool? InvoiceRejected { get; init; }
    public bool? InvoiceViewed { get; init; }
    public bool? InvoicePaid { get; init; }

    /// <summary>On the DAS-MEI due day (the 20th or the next business day).</summary>
    public bool? DasMeiReminder { get; init; }
}

/// <summary>Notification preferences of the signed-in person (<c>/v1/notification-preferences</c>).</summary>
public sealed record NotificationPreferences
{
    public PushPreferences Push { get; init; } = new();
}

/// <summary>
/// An NFS-e Arquivix Notas did not issue, imported read only from the national portal. <see cref="Direction"/> is
/// <c>issued</c> (the company is the provider) or <c>received</c> (the taker; <see cref="Notice"/> says it does not
/// count in the revenue). It never uses credits and cannot be cancelled or replaced here
/// (<c>409 ERROR_EXTERNAL_INVOICE_READ_ONLY</c>).
/// </summary>
public sealed record ExternalInvoice
{
    public string Id { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public bool ReadOnly { get; init; }
    public string? Notice { get; init; }
    public string CompanyId { get; init; } = string.Empty;
    public string Environment { get; init; } = string.Empty;
    public string Direction { get; init; } = string.Empty;

    /// <summary><c>authorized</c> or <c>cancelled</c>.</summary>
    public string Status { get; init; } = string.Empty;
    public string AccessKey { get; init; } = string.Empty;
    public string NfseNumber { get; init; } = string.Empty;

    /// <summary>Processed at the portal (<c>dhProc</c>).</summary>
    public string IssuedAt { get; init; } = string.Empty;
    public string CompetenceDate { get; init; } = string.Empty;

    /// <summary>Service amount (<c>vServ</c>), in reais.</summary>
    public decimal Amount { get; init; }
    public string? ProviderTaxId { get; init; }
    public string? ProviderName { get; init; }
    public string? TakerTaxId { get; init; }
    public string? TakerName { get; init; }

    /// <summary>National taxation code (<c>cTribNac</c>).</summary>
    public string? ServiceCode { get; init; }
    public string? ServiceDescription { get; init; }
    public string? CancelledAt { get; init; }
    public string ImportedAt { get; init; } = string.Empty;
}

/// <summary>Year total of each origin in <see cref="RevenueSummary.FaturadoPorOrigem"/>.</summary>
public sealed record RevenueByOrigin
{
    [JsonPropertyName("arquivix")] public decimal Arquivix { get; init; }
    [JsonPropertyName("externa")] public decimal Externa { get; init; }
}
