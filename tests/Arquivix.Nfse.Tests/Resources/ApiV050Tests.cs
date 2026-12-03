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
}
