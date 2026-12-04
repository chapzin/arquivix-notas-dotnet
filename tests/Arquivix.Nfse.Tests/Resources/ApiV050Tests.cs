namespace Arquivix.Nfse.Tests.Resources;

public class ApiV050Tests
{
    [Fact]
    public async Task Pix_key_get_set_and_delete()
    {
        var handler = TestHandler.Sequence(
            """{"data":null}""",
            """{"data":{"type":"email","key":"pix@exemplo.com","declaredByOwner":true,"matchesCompanyTaxId":false,"warning":"A chave não é o CNPJ","updatedAt":"2026-12-01T00:00:00Z"}}""",
            """{"data":null}""");
        using var client = TestClient.Create(handler);

        Assert.Null((await client.Companies.GetPixKeyAsync("c1")).Data);
        Assert.EndsWith("/companies/c1/pix-key", handler.Requests[0].Url);
        var key = (await client.Companies.SetPixKeyAsync("c1", new SetPixKeyParams(PixKeyTypes.Email, "pix@exemplo.com", true))).Data!;
        Assert.False(key.MatchesCompanyTaxId);
        Assert.Equal(HttpMethod.Put, handler.Requests[1].Method);
        Assert.Equal("""{"type":"email","key":"pix@exemplo.com","declaredByOwner":true}""", handler.Requests[1].Body);
        await client.Companies.DeletePixKeyAsync("c1");
        Assert.Equal(HttpMethod.Delete, handler.Requests[2].Method);
    }

    [Fact]
    public async Task Invoice_pix_and_paid_marking()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"invoiceId":"i1","copiaECola":"000201","amount":150.5}}""",
            """{"data":{"id":"i1","paidAt":"2026-12-02T10:00:00Z","viewedAt":"2026-12-01T09:00:00Z"}}""",
            """{"data":{"id":"i1","paidAt":null}}""");
        using var client = TestClient.Create(handler);

        Assert.Equal(150.5m, (await client.Invoices.PixAsync("i1")).Data!.Amount);
        Assert.EndsWith("/invoices/i1/pix", handler.Requests[0].Url);
        var paid = (await client.Invoices.MarkPaidAsync("i1")).Data!;
        Assert.Equal("2026-12-02T10:00:00Z", paid.PaidAt);
        Assert.NotNull(paid.ViewedAt);
        Assert.Equal(HttpMethod.Post, handler.Requests[1].Method);
        Assert.EndsWith("/invoices/i1/paid", handler.Requests[1].Url);
        Assert.Null((await client.Invoices.UnmarkPaidAsync("i1")).Data!.PaidAt);
        Assert.Equal(HttpMethod.Delete, handler.Requests[2].Method);
    }

    [Fact]
    public async Task Email_preferences()
    {
        var handler = TestHandler.Sequence("""{"data":{"dasMeiReminder":true}}""", """{"data":{"dasMeiReminder":false}}""");
        using var client = TestClient.Create(handler);

        Assert.True((await client.EmailPreferences.GetAsync()).Data!.DasMeiReminder);
        Assert.EndsWith("/email-preferences", handler.Requests[0].Url);
        Assert.False((await client.EmailPreferences.UpdateAsync(false)).Data!.DasMeiReminder);
        Assert.Equal(HttpMethod.Put, handler.Requests[1].Method);
        Assert.Equal("""{"dasMeiReminder":false}""", handler.Requests[1].Body);
    }

    private static string RevenueSummaryJson(string regime, string faixa, string excess) =>
        "{\"data\":{\"company_id\":\"c1\",\"year\":2026,\"regime\":\"" + regime + "\",\"faturado_ano\":102000," +
        "\"por_mes\":[8500,8500,8500,8500,8500,8500,8500,8500,8500,8500,8500,8500],\"limite_vigente\":81000," +
        "\"limite_regra\":\"MEI\",\"percentual_usado\":125.93,\"projecao_ano\":102000,\"faixa\":\"" + faixa + "\"," +
        excess + ",\"top_clientes\":[],\"top_servicos\":[]}}";

    [Fact]
    public async Task Revenue_summary_of_a_MEI_above_the_limit_carries_the_excess()
    {
        const string efeito = "Acima de 20% do limite: a empresa deixa de ser MEI desde 1º de janeiro (LC 123/2006, art. 18-A, §7º, III).";
        const string aviso = "Em 2025 o faturamento passou do limite do MEI: a empresa pode não ser mais MEI em 2026.";
        var handler = TestHandler.Sequence(RevenueSummaryJson("MEI", "passou",
            "\"excesso\":\"acima_20\",\"excesso_efeito\":\"" + efeito + "\",\"aviso_ano_anterior\":\"" + aviso + "\""));
        using var client = TestClient.Create(handler);

        var summary = (await client.Companies.RevenueSummaryAsync("c1", 2026)).Data!;

        Assert.Equal("acima_20", summary.Excesso);
        Assert.Equal(efeito, summary.ExcessoEfeito);
        Assert.Equal(aviso, summary.AvisoAnoAnterior);
    }

    [Fact]
    public async Task Revenue_summary_outside_the_MEI_has_no_excess()
    {
        var handler = TestHandler.Sequence(RevenueSummaryJson("Simples Nacional", "ok",
            "\"excesso\":null,\"excesso_efeito\":null,\"aviso_ano_anterior\":null"));
        using var client = TestClient.Create(handler);

        var summary = (await client.Companies.RevenueSummaryAsync("c1")).Data!;

        Assert.Equal("Simples Nacional", summary.Regime);
        Assert.Null(summary.Excesso);
        Assert.Null(summary.ExcessoEfeito);
        Assert.Null(summary.AvisoAnoAnterior);
    }

    [Fact]
    public async Task Revenue_summary_of_a_MEI_carries_the_next_DAS()
    {
        var handler = TestHandler.Sequence(RevenueSummaryJson("MEI", "atencao",
            "\"excesso\":null,\"proximo_das\":{\"vencimento\":\"2026-12-21\",\"competencia\":\"2026-11\",\"adiado_por\":\"domingo\"}"));
        using var client = TestClient.Create(handler);

        var summary = (await client.Companies.RevenueSummaryAsync("c1")).Data!;

        Assert.Equal(new RevenueNextDas { Vencimento = "2026-12-21", Competencia = "2026-11", AdiadoPor = "domingo" }, summary.ProximoDas);
    }

    [Fact]
    public async Task Revenue_summary_outside_the_MEI_has_no_next_DAS()
    {
        var handler = TestHandler.Sequence(RevenueSummaryJson("Lucro Presumido", "ok", "\"excesso\":null,\"proximo_das\":null"));
        using var client = TestClient.Create(handler);

        var summary = (await client.Companies.RevenueSummaryAsync("c1")).Data!;

        Assert.Null(summary.ProximoDas);
    }
}
