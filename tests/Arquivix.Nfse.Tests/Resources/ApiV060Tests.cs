using System.Net;

namespace Arquivix.Nfse.Tests.Resources;

public class ApiV060Tests
{
    private const string Reminder =
        """{"data":{"enabled":true,"daysAfterIssue":5,"maxReminders":2,"replyTo":null,"enabledAt":"2026-12-03T10:00:00Z","updatedAt":"2026-12-03T10:00:00Z"}}""";

    [Fact]
    public async Task Payment_reminder_get_and_set()
    {
        var handler = TestHandler.Sequence(Reminder, Reminder);
        using var client = TestClient.Create(handler);

        var got = (await client.Companies.GetPaymentReminderAsync("c1")).Data!;
        Assert.True(got.Enabled);
        Assert.Equal(2, got.MaxReminders);
        Assert.Null(got.ReplyTo);
        Assert.EndsWith("/companies/c1/payment-reminder", handler.Requests[0].Url);

        await client.Companies.SetPaymentReminderAsync("c1", new SetPaymentReminderParams { Enabled = true, DaysAfterIssue = 5 });
        Assert.Equal(HttpMethod.Put, handler.Requests[1].Method);
        Assert.Equal("""{"enabled":true,"daysAfterIssue":5}""", handler.Requests[1].Body);
    }

    [Fact]
    public async Task Payment_reminder_sends_an_explicit_null_reply_to()
    {
        var handler = TestHandler.Sequence(Reminder);
        using var client = TestClient.Create(handler);

        await client.Companies.SetPaymentReminderAsync("c1", new SetPaymentReminderParams { ReplyTo = null });
        Assert.Equal("""{"replyTo":null}""", handler.Requests[0].Body);
    }

    [Fact]
    public async Task Payment_reminder_invalid_days_is_an_error_result()
    {
        var handler = TestHandler.RespondJson(
            """{"statusCode":422,"code":"ERROR_PAYMENT_REMINDER_DAYS_INVALID","message":"1 a 30"}""",
            HttpStatusCode.UnprocessableEntity);
        using var client = TestClient.Create(handler);

        var result = await client.Companies.SetPaymentReminderAsync("c1", new SetPaymentReminderParams { DaysAfterIssue = 40 });
        Assert.Equal(PaymentReminderErrorCodes.DaysInvalid, result.Error!.Code);
        Assert.Equal(422, result.Error.Status);
    }

    [Fact]
    public async Task Devices_register_and_delete()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"id":"d1","platform":"android","createdAt":"2026-12-03T10:00:00Z","updatedAt":"2026-12-03T10:00:00Z"}}""",
            """{"data":{"deleted":true}}""");
        using var client = TestClient.Create(handler);

        var device = (await client.Devices.RegisterAsync(new RegisterDeviceParams("fcm-token", DevicePlatforms.Android))).Data!;
        Assert.Equal("d1", device.Id);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.EndsWith("/devices", handler.Requests[0].Url);
        Assert.Equal("""{"token":"fcm-token","platform":"android"}""", handler.Requests[0].Body);

        Assert.True((await client.Devices.DeleteAsync("d1")).Data!.Deleted);
        Assert.Equal(HttpMethod.Delete, handler.Requests[1].Method);
        Assert.EndsWith("/devices/d1", handler.Requests[1].Url);
    }

    [Fact]
    public async Task Devices_with_an_api_key_is_user_required()
    {
        var handler = TestHandler.RespondJson(
            """{"statusCode":403,"code":"ERROR_USER_REQUIRED","message":"sessão de pessoa"}""",
            HttpStatusCode.Forbidden);
        using var client = TestClient.Create(handler);

        var result = await client.Devices.RegisterAsync(new RegisterDeviceParams("t", DevicePlatforms.Ios));
        Assert.Equal(PushErrorCodes.UserRequired, result.Error!.Code);
        Assert.Equal(403, result.Error.Status);
    }

    [Fact]
    public async Task Notification_preferences_get_and_partial_update()
    {
        var all = """{"data":{"push":{"invoiceAuthorized":true,"invoiceRejected":true,"invoiceViewed":true,"invoicePaid":false,"dasMeiReminder":true}}}""";
        var handler = TestHandler.Sequence(all, all);
        using var client = TestClient.Create(handler);

        var prefs = (await client.NotificationPreferences.GetAsync()).Data!;
        Assert.False(prefs.Push.InvoicePaid);
        Assert.EndsWith("/notification-preferences", handler.Requests[0].Url);

        await client.NotificationPreferences.UpdateAsync(new PushPreferences { InvoicePaid = true });
        Assert.Equal(HttpMethod.Put, handler.Requests[1].Method);
        Assert.Equal("""{"push":{"invoicePaid":true}}""", handler.Requests[1].Body);
    }

    private const string External =
        """{"id":"e1","type":"nfse","source":"external","readOnly":true,"notice":null,"companyId":"c1","environment":"live","direction":"issued","status":"authorized","accessKey":"2304400","nfseNumber":"12","issuedAt":"2026-11-10T10:00:00Z","competenceDate":"2026-11-10","amount":150.5,"providerTaxId":"41834687000148","providerName":"Ana","takerTaxId":null,"takerName":null,"serviceCode":"010101","serviceDescription":"Corte","cancelledAt":null,"importedAt":"2026-11-11T00:00:00Z"}""";

    [Fact]
    public async Task External_invoices_list_with_filters_and_get()
    {
        var handler = TestHandler.Sequence(
            "{\"data\":[" + External + "],\"pagination\":{\"cursor\":null,\"hasMore\":false}}",
            "{\"data\":" + External + "}");
        using var client = TestClient.Create(handler);

        var page = (await client.ExternalInvoices.ListAsync(companyId: "c1", direction: "issued", year: 2026, limit: 10)).Data!;
        var item = Assert.Single(page.Data);
        Assert.True(item.ReadOnly);
        Assert.Equal(150.5m, item.Amount);
        Assert.Equal("12", item.NfseNumber);
        Assert.Contains("company_id=c1", handler.Requests[0].Url);
        Assert.Contains("direction=issued", handler.Requests[0].Url);
        Assert.Contains("year=2026", handler.Requests[0].Url);

        Assert.Equal("e1", (await client.ExternalInvoices.GetAsync("e1")).Data!.Id);
        Assert.EndsWith("/external-invoices/e1", handler.Requests[1].Url);
    }

    [Fact]
    public async Task Cancelling_an_external_invoice_is_read_only()
    {
        var handler = TestHandler.RespondJson(
            """{"statusCode":409,"code":"ERROR_EXTERNAL_INVOICE_READ_ONLY","message":"somente leitura"}""",
            HttpStatusCode.Conflict);
        using var client = TestClient.Create(handler);

        var result = await client.ExternalInvoices.GetAsync("e1");
        Assert.Equal(ExternalInvoiceErrorCodes.ReadOnly, result.Error!.Code);
    }

    [Fact]
    public async Task Overview_source_and_mixed_recent_lines()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"counts":{"authorized":1,"processing":0,"rejected":0,"viewed":0,"paid":0},"dailyActivity":[],"period":"7d","from":"a","to":"b","timezone":"America/Sao_Paulo","source":"all","recentInvoices":[{"id":"n1","status":"authorized","companyId":"c1","amount":100,"nfseNumber":7},{"id":"x1","type":"nfe","status":"authorized","companyId":"c1","environment":"test","amount":null,"number":3,"createdAt":"z"},{"id":"e1","type":"nfse","source":"external","readOnly":true,"status":"authorized","companyId":"c1","environment":"live","amount":"150.00","number":12,"accessKey":"k","createdAt":"z","authorizedAt":"z"}]}}""");
        using var client = TestClient.Create(handler);

        var overview = (await client.Invoices.OverviewAsync(source: "all")).Data!;
        Assert.Contains("source=all", handler.Requests[0].Url);
        Assert.Equal("all", overview.Source);
        Assert.Equal(3, overview.RecentInvoices.Count);
        Assert.True(overview.RecentInvoices[0].Extra!.ContainsKey("nfseNumber"));
        Assert.Null(overview.RecentInvoices[1].Amount);
        Assert.Equal("nfe", overview.RecentInvoices[1].Type);
        Assert.True(overview.RecentInvoices[2].IsExternal);
        Assert.Equal(150.00m, overview.RecentInvoices[2].Amount);
        Assert.Equal(12, overview.RecentInvoices[2].Number);
    }

    [Fact]
    public async Task Revenue_summary_by_origin()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"company_id":"c1","year":2026,"regime":"MEI","faturado_ano":1000,"por_mes":[0,0,0,0,0,0,0,0,0,0,0,1000],"origem":"externa","limite_base":"producao","faturado_por_origem":{"arquivix":4000,"externa":1000},"top_clientes":[]}}""");
        using var client = TestClient.Create(handler);

        var summary = (await client.Companies.RevenueSummaryAsync("c1", 2026, "externa")).Data!;
        Assert.Contains("origem=externa", handler.Requests[0].Url);
        Assert.Equal("externa", summary.Origem);
        Assert.Equal(4000m, summary.FaturadoPorOrigem!.Arquivix);
        Assert.Equal(1000m, summary.FaturadoPorOrigem.Externa);
        Assert.Equal("producao", summary.LimiteBase);
    }

    [Fact]
    public async Task Explained_error_with_the_screen_to_fix()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"id":"i1","status":"rejected","explainedError":{"codigo":"E0014","mensagem_leiga":"Número já usado","campo":"numeracao","tela":"empresa.numeracao","onde_corrigir":"Na página da empresa, em Numeração","acao":"falar_com_suporte","reconhecido":true,"mensagem_original":null}}}""");
        using var client = TestClient.Create(handler);

        var error = (await client.Invoices.GetAsync("i1")).Data!.ExplainedError!;
        Assert.Equal("empresa.numeracao", error.Tela);
        Assert.Equal("Na página da empresa, em Numeração", error.OndeCorrigir);
        Assert.Equal("falar_com_suporte", error.Acao);
    }
}
