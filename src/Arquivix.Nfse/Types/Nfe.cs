using System.Text.Json;
using System.Text.Json.Serialization;

namespace Arquivix.Nfse;

/// <summary>Revenue of a company in a calendar year against the MEI or Simples Nacional limit.</summary>
public sealed record RevenueSummary
{
    [JsonPropertyName("company_id")] public string CompanyId { get; init; } = "";
    [JsonPropertyName("year")] public int Year { get; init; }
    [JsonPropertyName("regime")] public string? Regime { get; init; }
    [JsonPropertyName("faturado_ano")] public decimal FaturadoAno { get; init; }

    /// <summary>12 totals in reais, January first.</summary>
    [JsonPropertyName("por_mes")] public IReadOnlyList<decimal> PorMes { get; init; } = Array.Empty<decimal>();

    [JsonPropertyName("limite_vigente")] public decimal? LimiteVigente { get; init; }
    [JsonPropertyName("limite_regra")] public string? LimiteRegra { get; init; }
    [JsonPropertyName("percentual_usado")] public decimal? PercentualUsado { get; init; }
    [JsonPropertyName("projecao_ano")] public decimal? ProjecaoAno { get; init; }

    /// <summary><c>ok</c>, <c>atencao</c>, <c>passou</c> or <c>null</c>.</summary>
    [JsonPropertyName("faixa")] public string? Faixa { get; init; }

    /// <summary>
    /// <c>ate_20</c> or <c>acima_20</c> when a MEI went above its limit (LC 123/2006, art. 18-A, §7º);
    /// <c>null</c> otherwise and outside the MEI.
    /// </summary>
    [JsonPropertyName("excesso")] public string? Excesso { get; init; }

    /// <summary>What the excess means for the MEI, in Portuguese, with the provision; <c>null</c> without an excess.</summary>
    [JsonPropertyName("excesso_efeito")] public string? ExcessoEfeito { get; init; }

    /// <summary>MEI only: the previous year went above its own limit, so the company may no longer be MEI this year, in Portuguese.</summary>
    [JsonPropertyName("aviso_ano_anterior")] public string? AvisoAnoAnterior { get; init; }

    /// <summary><c>todas</c>, <c>arquivix</c> or <c>externa</c>: the origin the months were filtered by.</summary>
    [JsonPropertyName("origem")] public string? Origem { get; init; }

    /// <summary>Year total per origin (notes issued here and NFS-e imported from the national portal).</summary>
    [JsonPropertyName("faturado_por_origem")] public RevenueByOrigin? FaturadoPorOrigem { get; init; }

    /// <summary>
    /// <c>producao</c>: the limit fields count only production (<c>live</c>) notes; with a test key they come from
    /// the production company with the same CNPJ, or count 0.
    /// </summary>
    [JsonPropertyName("limite_base")] public string? LimiteBase { get; init; }

    /// <summary>MEI only: the next DAS-MEI; <c>null</c> for any other regime.</summary>
    [JsonPropertyName("proximo_das")] public RevenueNextDas? ProximoDas { get; init; }

    [JsonPropertyName("top_clientes")] public IReadOnlyList<RevenueTopCustomer> TopClientes { get; init; } = Array.Empty<RevenueTopCustomer>();
    [JsonPropertyName("top_servicos")] public IReadOnlyList<RevenueTopService> TopServicos { get; init; } = Array.Empty<RevenueTopService>();
}

/// <summary>The next DAS-MEI, seen from today (Brasília time).</summary>
public sealed record RevenueNextDas
{
    /// <summary>Due date, YYYY-MM-DD: day 20, or the next business day when the 20th falls on a Saturday, Sunday or national holiday.</summary>
    [JsonPropertyName("vencimento")] public string Vencimento { get; init; } = "";

    /// <summary>The month this DAS pays, YYYY-MM.</summary>
    [JsonPropertyName("competencia")] public string Competencia { get; init; } = "";

    /// <summary>Why the due date left the 20th: <c>sábado</c>, <c>domingo</c> or <c>feriado nacional</c>; <c>null</c> when it did not.</summary>
    [JsonPropertyName("adiado_por")] public string? AdiadoPor { get; init; }
}

/// <summary>A customer among the largest of the year.</summary>
public sealed record RevenueTopCustomer
{
    [JsonPropertyName("nome")] public string Nome { get; init; } = "";
    [JsonPropertyName("total")] public decimal Total { get; init; }
}

/// <summary>A service among the largest of the year.</summary>
public sealed record RevenueTopService
{
    [JsonPropertyName("codigo")] public string? Codigo { get; init; }
    [JsonPropertyName("descricao")] public string Descricao { get; init; } = "";
    [JsonPropertyName("total")] public decimal Total { get; init; }
}

/// <summary>What the government already has from the DPS numbering of a company.</summary>
public sealed record DpsNumberingCheck
{
    public string? Series { get; init; }
    public long NextNumber { get; init; }
    public IReadOnlyList<long> UsedNumbers { get; init; } = Array.Empty<long>();
    public long SuggestedNext { get; init; }
    public bool MoreMayBeUsed { get; init; }
    public string? CheckedAt { get; init; }
}

/// <summary>Whether a procurador certificate can sign for the company.</summary>
public sealed record ProcuradorCertificate
{
    public bool Available { get; init; }
    public string? TaxId { get; init; }
    public bool CompanyProxy { get; init; }
}

/// <summary>Last NF-e or NFC-e number used in a series.</summary>
public sealed record NfeLastNumber
{
    public string CompanyId { get; init; } = "";
    public int Series { get; init; }
    public long LastNumber { get; init; }
}

/// <summary>A range of NF-e or NFC-e numbers skipped in a series.</summary>
public sealed record NfeNumberGap
{
    public string CompanyId { get; init; } = "";
    public int Series { get; init; }
    public long Start { get; init; }
    public long End { get; init; }
}

/// <summary>Body of an inutilization; <see cref="Type"/> is <c>nfe</c> or <c>nfce</c>.</summary>
public sealed record NfeInutilizationParams
{
    public required string Type { get; init; }
    public required string CompanyId { get; init; }
    public required int Series { get; init; }
    public required long Start { get; init; }
    public required long End { get; init; }
    public required string Justification { get; init; }
}

/// <summary>Whether the carrier is credentialed to issue CT-e at the SVRS.</summary>
public sealed record CteReadiness
{
    public string Status { get; init; } = "";
    public string? Message { get; init; }
    public string? Credential { get; init; }
    public string? CheckedAt { get; init; }
}

/// <summary>One field changed by a CT-e correction letter.</summary>
public sealed record CteCorrection
{
    public required string Group { get; init; }
    public required string Field { get; init; }
    public required string Value { get; init; }
    public int? Item { get; init; }
}

/// <summary>CT-e list filters.</summary>
public sealed record CteListParams
{
    public string? CompanyId { get; init; }
    public string? Status { get; init; }
    public int? Limit { get; init; }
    public string? Cursor { get; init; }
}

/// <summary>National service codes suggested for a description.</summary>
public sealed record ServiceCodeSuggestion
{
    [JsonPropertyName("candidatos")] public IReadOnlyList<ServiceCodeCandidate> Candidatos { get; init; } = Array.Empty<ServiceCodeCandidate>();
    [JsonPropertyName("aviso_mei")] public ServiceCodeMeiWarning? AvisoMei { get; init; }
}

/// <summary>A suggested code; <see cref="Confianca"/> is <c>alta</c>, <c>media</c> or <c>baixa</c>.</summary>
public sealed record ServiceCodeCandidate
{
    [JsonPropertyName("cTribNac")] public string CTribNac { get; init; } = "";
    [JsonPropertyName("item_lc116")] public string? ItemLc116 { get; init; }
    [JsonPropertyName("descricao")] public string Descricao { get; init; } = "";
    [JsonPropertyName("motivo")] public string? Motivo { get; init; }
    [JsonPropertyName("confianca")] public string Confianca { get; init; } = "";
}

/// <summary>Warning when the activity is not allowed for a MEI.</summary>
public sealed record ServiceCodeMeiWarning
{
    [JsonPropertyName("ocupacao")] public string? Ocupacao { get; init; }
    [JsonPropertyName("mensagem")] public string Mensagem { get; init; } = "";
    [JsonPropertyName("fonte")] public string? Fonte { get; init; }
}
