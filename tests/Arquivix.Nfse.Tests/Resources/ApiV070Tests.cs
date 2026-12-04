using System.Net;

namespace Arquivix.Nfse.Tests.Resources;

public class ApiV070Tests
{
    [Fact]
    public async Task Set_payment_terms_sends_both_keys_even_when_null()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"id":"i1","paymentDueDate":"2026-12-20","paymentReminder":true}}""",
            """{"data":{"id":"i1","paymentDueDate":null,"paymentReminder":null}}""");
        using var client = TestClient.Create(handler);

        var invoice = (await client.Invoices.SetPaymentTermsAsync("i1", "2026-12-20", true)).Data!;
        Assert.Equal("2026-12-20", invoice.PaymentDueDate);
        Assert.True(invoice.PaymentReminder);
        Assert.Equal(HttpMethod.Put, handler.Requests[0].Method);
        Assert.EndsWith("/invoices/i1/payment-terms", handler.Requests[0].Url);
        Assert.Equal("""{"dueDate":"2026-12-20","reminder":true}""", handler.Requests[0].Body);

        var cleared = (await client.Invoices.SetPaymentTermsAsync("i1", null, null)).Data!;
        Assert.Null(cleared.PaymentDueDate);
        Assert.Null(cleared.PaymentReminder);
        Assert.Equal("""{"dueDate":null,"reminder":null}""", handler.Requests[1].Body);
    }

    [Theory]
    [InlineData(409, "ERROR_INVOICE_NOT_PAYABLE")]
    [InlineData(422, "ERROR_PAYMENT_DUE_DATE_INVALID")]
    public async Task Set_payment_terms_errors(int status, string code)
    {
        var handler = TestHandler.RespondJson(
            "{\"statusCode\":" + status + ",\"code\":\"" + code + "\",\"message\":\"x\"}",
            (HttpStatusCode)status);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.SetPaymentTermsAsync("i1", "2026-12-20", null);
        Assert.Equal(code, result.Error!.Code);
        Assert.Equal(status, result.Error.Status);
        Assert.Contains(code, new[] { PaymentTermsErrorCodes.InvoiceNotPayable, PaymentTermsErrorCodes.DueDateInvalid });
    }

    [Fact]
    public async Task List_payment_filter_and_receivable_count()
    {
        var handler = TestHandler.Sequence(
            """{"data":[],"pagination":{"limit":20,"hasMore":false,"nextCursor":null}}""",
            """{"data":{"counts":{"authorized":3,"processing":0,"rejected":0,"viewed":1,"paid":1,"receivable":2},"dailyActivity":[],"period":"7d","from":"2026-11-28","to":"2026-12-04","timezone":"America/Sao_Paulo"}}""");
        using var client = TestClient.Create(handler);

        await client.Invoices.ListAsync(new InvoiceListParams { Payment = "receivable" });
        Assert.Contains("payment=receivable", handler.Requests[0].Url);
        Assert.Equal(2, (await client.Invoices.OverviewAsync()).Data!.Counts.Receivable);
    }

    [Fact]
    public async Task Pix_unavailable_reason()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"invoiceId":"i1","copiaECola":null,"amount":null,"unavailable":{"code":"ISS_WITHHELD_WITHOUT_AMOUNT","message":"ISS retido sem o valor."}}}""");
        using var client = TestClient.Create(handler);

        var pix = (await client.Invoices.PixAsync("i1")).Data!;
        Assert.Null(pix.CopiaECola);
        Assert.Equal("ISS_WITHHELD_WITHOUT_AMOUNT", pix.Unavailable!.Code);
    }
}
