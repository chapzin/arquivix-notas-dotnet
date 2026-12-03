namespace Arquivix.Nfse.Tests.Resources;

public class ApiV040Tests
{
    private const string Page = """{"data":[],"pagination":{"limit":10,"hasMore":false,"nextCursor":null}}""";

    [Fact]
    public async Task RevenueSummary_parses_the_snake_case_fields()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"company_id":"c1","year":2026,"regime":"MEI","faturado_ano":60000.5,"por_mes":[1,2,3,4,5,6,7,8,9,10,11,12],"limite_vigente":81000,"limite_regra":"mei","percentual_usado":74.1,"projecao_ano":72000,"faixa":"atencao","top_clientes":[{"nome":"Maria","total":100}],"top_servicos":[{"codigo":"010101","descricao":"Consultoria","total":50}]}}""",
            """{"data":{"company_id":"c1","year":2026,"faixa":null}}""");
        using var client = TestClient.Create(handler);

        var summary = (await client.Companies.RevenueSummaryAsync("c1", 2026)).Data!;
        Assert.Equal(60000.5m, summary.FaturadoAno);
        Assert.Equal(12, summary.PorMes.Count);
        Assert.Equal("atencao", summary.Faixa);
        Assert.Equal("Maria", summary.TopClientes[0].Nome);
        Assert.Equal("010101", summary.TopServicos[0].Codigo);
        Assert.EndsWith("/companies/c1/revenue-summary?year=2026", handler.Requests[0].Url);

        var current = (await client.Companies.RevenueSummaryAsync("c1")).Data!;
        Assert.Null(current.Faixa);
        Assert.EndsWith("/companies/c1/revenue-summary", handler.Requests[1].Url);
    }

    [Fact]
    public async Task Dps_check_and_confirm()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"series":"1","nextNumber":10,"usedNumbers":[10,11],"suggestedNext":12,"moreMayBeUsed":false}}""",
            """{"data":{"lastNumber":11,"series":"1"}}""",
            """{"data":{"lastNumber":11,"series":"1"}}""");
        using var client = TestClient.Create(handler);

        var check = (await client.DpsSequence.CheckAsync("c1")).Data!;
        Assert.Equal(new long[] { 10, 11 }, check.UsedNumbers);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        await client.DpsSequence.ConfirmAsync("c1", 11);
        Assert.Equal("""{"lastNumber":11}""", handler.Requests[1].Body);
        await client.DpsSequence.ConfirmAsync("c1");
        Assert.True(string.IsNullOrEmpty(handler.Requests[2].Body));
    }

    [Fact]
    public async Task Procurador_and_cte_readiness()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"available":true,"taxId":"12345678000195","companyProxy":false}}""",
            """{"data":{"status":"ready","message":"ok","checkedAt":"2026-12-01T00:00:00Z"}}""");
        using var client = TestClient.Create(handler);

        Assert.True((await client.Certificates.ProcuradorAsync("c1")).Data!.Available);
        Assert.EndsWith("/companies/c1/certificates/procurador", handler.Requests[0].Url);
        Assert.Equal("ready", (await client.Cte.ReadinessAsync("c1")).Data!.Status);
        Assert.EndsWith("/cte/readiness?companyId=c1", handler.Requests[1].Url);
    }

    [Fact]
    public async Task Cte_create_sends_the_idempotency_key_and_correct_sends_the_list()
    {
        var handler = TestHandler.Sequence("""{"data":{"id":"t1","status":"processing"}}""", """{"data":{"id":"t1"}}""");
        using var client = TestClient.Create(handler);

        var cte = await client.Cte.CreateAsync(new { companyId = "c1" }, "key-9");
        Assert.Equal("processing", cte.Data.GetProperty("status").GetString());
        Assert.Equal("key-9", handler.Requests[0].Headers["Idempotency-Key"]);

        await client.Cte.CorrectAsync("t1", new[] { new CteCorrection { Group = "ide", Field = "natOp", Value = "Frete" } });
        Assert.EndsWith("/cte/t1/correction", handler.Requests[1].Url);
        Assert.Equal("""{"corrections":[{"group":"ide","field":"natOp","value":"Frete"}]}""", handler.Requests[1].Body);
    }

    [Fact]
    public async Task Number_gaps_and_inutilization()
    {
        var handler = TestHandler.Sequence(
            """{"data":[{"companyId":"c1","series":1,"start":5,"end":7}]}""",
            """{"data":{"id":"i1"}}""");
        using var client = TestClient.Create(handler);

        var gaps = (await client.Invoices.NumberGapsAsync("nfe", "c1")).Data!;
        Assert.Equal(7, gaps[0].End);
        Assert.EndsWith("/invoices/number-gaps?type=nfe&companyId=c1", handler.Requests[0].Url);

        await client.Invoices.CreateInutilizationAsync(
            new NfeInutilizationParams { Type = "nfe", CompanyId = "c1", Series = 1, Start = 5, End = 7, Justification = "numeracao pulada por erro" },
            "key-2");
        Assert.Equal("key-2", handler.Requests[1].Headers["Idempotency-Key"]);
        Assert.Contains("\"start\":5", handler.Requests[1].Body);
    }

    [Fact]
    public async Task New_filters_go_in_the_query()
    {
        var handler = TestHandler.Sequence(Page, Page, Page);
        using var client = TestClient.Create(handler);

        await client.Invoices.ListAsync(new InvoiceListParams { Type = "nfce", Origin = "api" });
        Assert.EndsWith("/invoices?type=nfce&origin=api", handler.Requests[0].Url);
        await client.Schedules.ListAsync(new ScheduleListParams { Type = "nfe" });
        Assert.EndsWith("/schedules?type=nfe", handler.Requests[1].Url);
        await client.Webhooks.Deliveries.ListAsync(new WebhookDeliveryListParams { InvoiceId = "inv1", EventType = "nfe.document.authorized", Status = "failed" });
        Assert.EndsWith("/webhooks/deliveries?invoice_id=inv1&event_type=nfe.document.authorized&status=failed", handler.Requests[2].Url);
    }

    [Fact]
    public async Task Ignore_sends_the_reason()
    {
        var handler = TestHandler.Sequence("""{"data":{"id":"o1","status":"ignored"}}""");
        using var client = TestClient.Create(handler);

        await client.IntegrationOperations.IgnoreAsync("o1", "duplicada");
        Assert.Equal("""{"reason":"duplicada"}""", handler.Requests[0].Body);
    }

    [Fact]
    public async Task Service_code_suggestion_is_a_preview()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"candidatos":[{"cTribNac":"010101","item_lc116":"1.01","descricao":"Analise","motivo":"m","confianca":"alta"}],"aviso_mei":{"ocupacao":"x","mensagem":"y","fonte":"z"}}}""");
        using var client = TestClient.Create(handler);

        var s = (await client.ServiceCodes.SuggestAsync("desenvolvimento", "c1")).Data!;
        Assert.Equal("010101", s.Candidatos[0].CTribNac);
        Assert.Equal("1.01", s.Candidatos[0].ItemLc116);
        Assert.Equal("z", s.AvisoMei!.Fonte);
        Assert.Contains("/service-codes/suggest?q=desenvolvimento&company_id=c1", handler.Requests[0].Url);
    }
}
