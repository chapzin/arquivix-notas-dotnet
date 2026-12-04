using System.Net;

namespace Arquivix.Nfse.Tests.Resources;

public class ApiV080Tests
{
    private const string Operation =
        "\"id\":\"op1\",\"amountCents\":100000,\"commercialState\":\"paid\",\"currency\":\"BRL\",\"fiscalStatus\":\"none\",\"operationKey\":\"asaas:pay_1\"";

    [Fact]
    public async Task Update_sends_issue_on_payment_and_reads_credential_hints()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"id":"c1","provider":"asaas","issueOnPayment":false,"credentialHints":{"access_token":"WXYZ","webhookToken":null}}}""");
        using var client = TestClient.Create(handler);

        var conn = (await client.IntegrationConnections.UpdateAsync("c1", false)).Data!;
        Assert.Equal(HttpMethod.Patch, handler.Requests[0].Method);
        Assert.EndsWith("/integrations/connections/c1", handler.Requests[0].Url);
        Assert.Equal("""{"issueOnPayment":false}""", handler.Requests[0].Body);
        Assert.False(conn.IssueOnPayment);
        Assert.Equal("WXYZ", conn.CredentialHints["access_token"]);
        Assert.Null(conn.CredentialHints["webhookToken"]);
    }

    [Fact]
    public async Task Issue_on_payment_in_live_is_locked()
    {
        var handler = TestHandler.RespondJson(
            """{"statusCode":409,"code":"ERROR_INTEGRATION_ISSUE_ON_PAYMENT_LOCKED","message":"x"}""",
            HttpStatusCode.Conflict);
        using var client = TestClient.Create(handler);

        var result = await client.IntegrationConnections.UpdateAsync("c1", true);
        Assert.Equal(409, result.Error!.Status);
        Assert.Equal(IntegrationPaymentErrorCodes.IssueOnPaymentLocked, result.Error.Code);
    }

    [Fact]
    public async Task Create_sends_issue_on_payment_only_when_given()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"id":"c1","secrets":{}}}""",
            """{"data":{"id":"c2","secrets":{}}}""");
        using var client = TestClient.Create(handler);
        var credentials = new Dictionary<string, string> { ["access_token"] = "x" };

        await client.IntegrationConnections.CreateAsync(new IntegrationConnectionCreateParams
        {
            Provider = "asaas",
            CompanyId = "co",
            Credentials = credentials,
            IssueOnPayment = true,
        });
        await client.IntegrationConnections.CreateAsync(new IntegrationConnectionCreateParams
        {
            Provider = "asaas",
            CompanyId = "co",
            Credentials = credentials,
        });
        Assert.Contains("\"issueOnPayment\":true", handler.Requests[0].Body);
        Assert.DoesNotContain("issueOnPayment", handler.Requests[1].Body);
    }

    [Fact]
    public async Task List_unmatched_sends_filters_and_reads_candidates()
    {
        var handler = TestHandler.Sequence(
            "{\"data\":[{" + Operation + ",\"paymentMatch\":\"ambiguous\",\"paidInvoiceId\":null,\"candidates\":["
            + "{\"invoiceId\":\"a\",\"nfseNumber\":\"7\",\"amountCents\":100000,\"issuedAt\":\"2026-12-01T00:00:00Z\",\"paidAt\":null},"
            + "{\"invoiceId\":\"b\",\"nfseNumber\":null,\"amountCents\":100000,\"issuedAt\":\"2026-12-02T00:00:00Z\",\"paidAt\":null}]}]}");
        using var client = TestClient.Create(handler);

        var rows = (await client.IntegrationPayments.ListUnmatchedAsync("test", 10)).Data!;
        Assert.Contains("/integrations/payments/unmatched?", handler.Requests[0].Url);
        Assert.Contains("environment=test", handler.Requests[0].Url);
        Assert.Contains("limit=10", handler.Requests[0].Url);
        var row = Assert.Single(rows);
        Assert.Equal("op1", row.Id);
        Assert.Equal("ambiguous", row.PaymentMatch);
        Assert.Equal(2, row.Candidates.Count);
        Assert.Equal("7", row.Candidates[0].NfseNumber);
        Assert.Null(row.Candidates[1].NfseNumber);
    }

    [Fact]
    public async Task Match_payment_sends_the_invoice_and_unknown_match_passes_through()
    {
        var handler = TestHandler.Sequence(
            "{\"data\":{" + Operation + ",\"paymentMatch\":\"matched\",\"paidInvoiceId\":\"b\"}}",
            "{\"data\":{" + Operation + ",\"paymentMatch\":\"future_state\",\"paidInvoiceId\":null}}");
        using var client = TestClient.Create(handler);

        var op = (await client.IntegrationOperations.MatchPaymentAsync("op1", "b")).Data!;
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.EndsWith("/integrations/operations/op1/match", handler.Requests[0].Url);
        Assert.Equal("""{"invoiceId":"b"}""", handler.Requests[0].Body);
        Assert.Equal("matched", op.PaymentMatch);
        Assert.Equal("b", op.PaidInvoiceId);

        var next = (await client.IntegrationOperations.MatchPaymentAsync("op1", "b")).Data!;
        Assert.Equal("future_state", next.PaymentMatch);
    }
}
