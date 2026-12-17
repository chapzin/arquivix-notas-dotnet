#pragma warning disable CS0618 // the deprecated verifier stays tested until 2027-06-30

namespace Arquivix.Nfse.Tests;

public class WebhookSignatureTests
{
    private const string Body = """{"type":"nfse.invoice.authorized","data":{"id":"inv_1"}}""";
    private const string Secret = "whsec_test_123";
    private const string Signature = "sha256=8f9bd040d8f717b19618ab3395ddfa4b8c176b8dc863195227b88dd85426bbbc";

    [Fact]
    public void Accepts_the_known_HMAC_SHA256_vector()
    {
        Assert.True(ArquivixWebhooks.VerifySignature(Body, Signature, Secret));
        Assert.True(ArquivixWebhooks.VerifySignature(Body, $"  {Signature}  ", Secret));
        Assert.True(ArquivixWebhooks.VerifySignature(
            System.Text.Encoding.UTF8.GetBytes(Body),
            Signature,
            Secret));
    }

    [Fact]
    public void Rejects_a_tampered_body()
    {
        Assert.False(ArquivixWebhooks.VerifySignature(Body + " ", Signature, Secret));
        Assert.False(ArquivixWebhooks.VerifySignature("""{"type":"nfse.invoice.rejected","data":{"id":"inv_1"}}""", Signature, Secret));
    }

    [Fact]
    public void Rejects_the_wrong_secret()
    {
        Assert.False(ArquivixWebhooks.VerifySignature(Body, Signature, "whsec_other"));
        Assert.False(ArquivixWebhooks.VerifySignature(Body, Signature, string.Empty));
        Assert.False(ArquivixWebhooks.VerifySignature(Body, Signature, null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("8f9bd040d8f717b19618ab3395ddfa4b8c176b8dc863195227b88dd85426bbbc")]
    [InlineData("sha256=not-hex-not-hex-not-hex-not-hex-not-hex-not-hex-not-hex-not-")]
    [InlineData("sha1=8f9bd040d8f717b19618ab3395ddfa4b8c176b8dc863195227b88dd85426bbbc")]
    [InlineData("sha256=8F9BD040D8F717B19618AB3395DDFA4B8C176B8DC863195227B88DD85426BBBC")]
    public void Rejects_malformed_signature_headers(string? header)
    {
        Assert.False(ArquivixWebhooks.VerifySignature(Body, header, Secret));
    }

    [Fact]
    public void Rejects_null_body()
    {
        Assert.False(ArquivixWebhooks.VerifySignature((string)null!, Signature, Secret));
        Assert.False(ArquivixWebhooks.VerifySignature((byte[])null!, Signature, Secret));
    }

    [Fact]
    public void Webhook_event_catalog_matches_the_contract()
    {
        Assert.Equal(51, WebhookEvents.All.Count);
        Assert.Contains(WebhookEvents.InvoiceTakerRejected, WebhookEvents.All);
        Assert.Contains(WebhookEvents.InvoiceCancelled, WebhookEvents.All);
        Assert.Contains(WebhookEvents.InvoiceCancellationRejected, WebhookEvents.All);
        Assert.Contains(WebhookEvents.InvoiceFiscalDiscrepancy, WebhookEvents.All);
        Assert.DoesNotContain(WebhookEvents.WebhookTest, WebhookEvents.All);
        Assert.Contains(WebhookEvents.InvoiceAuthorized, WebhookEvents.All);
        Assert.Contains(WebhookEvents.InvoiceEmailFailed, WebhookEvents.All);
    }

    private const string V1Secret = "whsec_test_123";
    private const string V1Timestamp = "1797528000";
    private const string V1Body = """{"id":"evt_1","type":"nfse.invoice.authorized"}""";
    private const string V1Signature = "v1=426d10cefb4f5edfa3120727c67d6553affe160f8a5a86551f93e20c04b7f2a5";
    private static readonly DateTimeOffset V1Now = DateTimeOffset.FromUnixTimeSeconds(1797528000);

    private static bool VerifyV1(
        string body = V1Body,
        string? timestamp = V1Timestamp,
        string? signature = V1Signature,
        string secret = V1Secret,
        DateTimeOffset? now = null,
        TimeSpan? tolerance = null)
        => ArquivixWebhooks.VerifySignatureV1(body, timestamp, signature, secret, tolerance, now ?? V1Now);

    [Fact]
    public void V1_accepts_the_known_vector()
    {
        Assert.True(VerifyV1());
        Assert.True(VerifyV1(timestamp: " " + V1Timestamp, signature: V1Signature + "\n"));
        Assert.True(ArquivixWebhooks.VerifySignatureV1(
            System.Text.Encoding.UTF8.GetBytes(V1Body), V1Timestamp, V1Signature, V1Secret, now: V1Now));
    }

    [Fact]
    public void V1_accepts_300_seconds_in_both_directions_and_rejects_beyond()
    {
        Assert.True(VerifyV1(now: V1Now.AddSeconds(300)));
        Assert.True(VerifyV1(now: V1Now.AddSeconds(-300)));
        Assert.False(VerifyV1(now: V1Now.AddSeconds(360)));
        Assert.False(VerifyV1(now: V1Now.AddSeconds(-360)));
        Assert.True(VerifyV1(now: V1Now.AddSeconds(360), tolerance: TimeSpan.FromMinutes(10)));
    }

    [Fact]
    public void V1_rejects_a_tampered_body_or_a_wrong_secret()
    {
        Assert.False(VerifyV1(body: V1Body.Replace("evt_1", "evt_2", StringComparison.Ordinal)));
        Assert.False(VerifyV1(secret: "whsec_other"));
        Assert.False(VerifyV1(secret: ""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1797528000.5")]
    [InlineData("1797528001")]
    public void V1_rejects_a_missing_or_malformed_timestamp(string? timestamp)
        => Assert.False(VerifyV1(timestamp: timestamp));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("426d10cefb4f5edfa3120727c67d6553affe160f8a5a86551f93e20c04b7f2a5")]
    [InlineData("sha256=426d10cefb4f5edfa3120727c67d6553affe160f8a5a86551f93e20c04b7f2a5")]
    [InlineData("v1=426D10CEFB4F5EDFA3120727C67D6553AFFE160F8A5A86551F93E20C04B7F2A5")]
    [InlineData("v1=426d10cefb4f5edfa3120727c67d6553affe160f8a5a86551f93e20c04b7f2")]
    [InlineData("v1=zzzz")]
    public void V1_rejects_a_missing_or_malformed_signature(string? signature)
        => Assert.False(VerifyV1(signature: signature));
}
