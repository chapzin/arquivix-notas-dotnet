using System.Text.Json.Serialization;

namespace Arquivix.Nfse;

/// <summary>Pix key types accepted by <c>PUT /v1/companies/{id}/pix-key</c>.</summary>
public static class PixKeyTypes
{
    public const string Cpf = "cpf";
    public const string Cnpj = "cnpj";
    public const string Email = "email";
    public const string Phone = "phone";
    public const string Random = "random";
}

/// <summary>
/// Pix key of a company. A CPF or phone key comes masked. <see cref="Warning"/> (Portuguese) is set when the key is
/// not the CNPJ of the company. The Pix is static: there is no automatic reconciliation.
/// </summary>
public sealed record PixKey
{
    public string Type { get; init; } = string.Empty;
    public string Key { get; init; } = string.Empty;
    public bool DeclaredByOwner { get; init; }
    public bool MatchesCompanyTaxId { get; init; }
    public string? Warning { get; init; }
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>
/// Body of <c>Companies.SetPixKeyAsync</c>. <see cref="DeclaredByOwner"/> must be <c>true</c> when the key is not the
/// CNPJ of the company.
/// </summary>
public sealed record SetPixKeyParams(string Type, string Key, bool? DeclaredByOwner = null);

/// <summary>
/// Static Pix BR Code of what the customer pays according to the authorized NFS-e; <see cref="CopiaECola"/> and
/// <see cref="Amount"/> are null when the company has no key, the note is not authorized, it is already marked paid,
/// or the amount is in doubt (then <see cref="Unavailable"/> says why).
/// </summary>
public sealed record InvoicePix
{
    public string InvoiceId { get; init; } = string.Empty;
    public string? CopiaECola { get; init; }
    public decimal? Amount { get; init; }
    public InvoicePixUnavailable? Unavailable { get; init; }
}

/// <summary>
/// Why a note goes without a Pix. <see cref="Code"/> is <c>WITHHOLDING_NOT_ALLOWED_FOR_REGIME</c>,
/// <c>UNKNOWN_REGIME_WITH_WITHHOLDING</c>, <c>ISS_WITHHELD_WITHOUT_AMOUNT</c>, <c>ISS_WITHHELD_BY_INTERMEDIARY</c>,
/// <c>CALCULATION_INCONSISTENT</c>, <c>NET_DIFFERS_FROM_NFSE</c> or <c>AMOUNT_NOT_POSITIVE</c>; <see cref="Message"/>
/// is in Portuguese, for the issuer.
/// </summary>
public sealed record InvoicePixUnavailable(string Code, string Message);

/// <summary>E-mail preferences of the account: <see cref="DasMeiReminder"/> is the monthly DAS-MEI reminder.</summary>
public sealed record EmailPreferences(bool DasMeiReminder);

/// <summary>
/// The last error of a note in plain Portuguese. <see cref="Acao"/> is <c>corrigir_campo</c>, <c>tentar_depois</c>,
/// <c>falar_com_contador</c>, <c>cadastrar_na_prefeitura</c> or <c>falar_com_suporte</c>.
/// </summary>
public sealed record ExplainedError
{
    [JsonPropertyName("codigo")] public string Codigo { get; init; } = string.Empty;
    [JsonPropertyName("mensagem_leiga")] public string MensagemLeiga { get; init; } = string.Empty;
    [JsonPropertyName("campo")] public string? Campo { get; init; }

    /// <summary>
    /// Panel screen where the field is fixed: <c>nota.cliente</c>, <c>nota.servico</c>, <c>nota.data</c>,
    /// <c>empresa</c>, <c>empresa.numeracao</c>, <c>empresa.certificado</c> or null.
    /// </summary>
    [JsonPropertyName("tela")] public string? Tela { get; init; }

    /// <summary>Where to fix it, in plain Portuguese, or null.</summary>
    [JsonPropertyName("onde_corrigir")] public string? OndeCorrigir { get; init; }

    [JsonPropertyName("acao")] public string Acao { get; init; } = string.Empty;
    [JsonPropertyName("reconhecido")] public bool Reconhecido { get; init; }
    [JsonPropertyName("mensagem_original")] public string? MensagemOriginal { get; init; }
}

/// <summary>What the Sefin may refuse, in plain Portuguese. A warning only: it never blocks.</summary>
public sealed record Pendency
{
    [JsonPropertyName("campo")] public string Campo { get; init; } = string.Empty;
    [JsonPropertyName("mensagem")] public string Mensagem { get; init; } = string.Empty;
    [JsonPropertyName("sugestao")] public string Sugestao { get; init; } = string.Empty;
}
