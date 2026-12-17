using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Arquivix.Nfse;

/// <summary>Webhook payload signature verification (HMAC-SHA256, constant-time).</summary>
public static partial class ArquivixWebhooks
{
    private const string ObsoleteMessage =
        "Use VerifySignatureV1: X-Arquivix-Signature has no timestamp and is sent only until 2027-06-30.";

    /// <summary>Default tolerance of <see cref="VerifySignatureV1(byte[], string, string, string, TimeSpan?, DateTimeOffset?)"/>: 5 minutes.</summary>
    public static readonly TimeSpan DefaultTolerance = TimeSpan.FromSeconds(300);

    [GeneratedRegex("^sha256=([0-9a-f]{64})$")]
    private static partial Regex SignatureRegex();

    [GeneratedRegex("^v1=([0-9a-f]{64})$")]
    private static partial Regex SignatureV1Regex();

    [GeneratedRegex("^[0-9]{1,12}$")]
    private static partial Regex TimestampRegex();

    /// <summary>
    /// Verifies <c>X-Arquivix-Timestamp</c> and <c>X-Arquivix-Signature-V1</c> (<c>v1=&lt;hex&gt;</c>,
    /// the HMAC-SHA256 of <c>&lt;timestamp&gt;.&lt;raw body&gt;</c>) and rejects a timestamp more than
    /// <paramref name="tolerance"/> away from <paramref name="now"/>, so a captured delivery cannot be
    /// replayed. The comparison is constant-time.
    /// </summary>
    /// <param name="rawBody">The exact bytes the server signed.</param>
    /// <param name="timestampHeader">The <c>X-Arquivix-Timestamp</c> header (Unix seconds).</param>
    /// <param name="signatureHeader">The <c>X-Arquivix-Signature-V1</c> header, e.g. <c>v1=426d...</c>.</param>
    /// <param name="secret">The webhook signing secret (e.g. <c>whsec_...</c>).</param>
    /// <param name="tolerance">How far the timestamp may be from now; default 5 minutes.</param>
    /// <param name="now">The current time; default <see cref="DateTimeOffset.UtcNow"/>.</param>
    /// <returns><c>true</c> when the signature is valid and the timestamp recent.</returns>
    public static bool VerifySignatureV1(
        byte[]? rawBody,
        string? timestampHeader,
        string? signatureHeader,
        string? secret,
        TimeSpan? tolerance = null,
        DateTimeOffset? now = null)
    {
        if (rawBody is null || timestampHeader is null || signatureHeader is null ||
            secret is null || secret.Length == 0)
        {
            return false;
        }

        var timestamp = timestampHeader.Trim();
        if (!TimestampRegex().IsMatch(timestamp))
        {
            return false;
        }

        var currentSeconds = (now ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var maxSeconds = (long)(tolerance ?? DefaultTolerance).TotalSeconds;
        if (Math.Abs(currentSeconds - long.Parse(timestamp, System.Globalization.CultureInfo.InvariantCulture)) > maxSeconds)
        {
            return false;
        }

        var match = SignatureV1Regex().Match(signatureHeader.Trim());
        if (!match.Success)
        {
            return false;
        }

        var received = Convert.FromHexString(match.Groups[1].Value);
        var prefix = Encoding.ASCII.GetBytes(timestamp + ".");
        var signed = new byte[prefix.Length + rawBody.Length];
        prefix.CopyTo(signed, 0);
        rawBody.CopyTo(signed, prefix.Length);
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return CryptographicOperations.FixedTimeEquals(received, hmac.ComputeHash(signed));
    }

    /// <summary>Verifies the v1 signature against the UTF-8 bytes of the raw body.</summary>
    /// <param name="rawBody">The exact body the server signed.</param>
    /// <param name="timestampHeader">The <c>X-Arquivix-Timestamp</c> header.</param>
    /// <param name="signatureHeader">The <c>X-Arquivix-Signature-V1</c> header.</param>
    /// <param name="secret">The webhook signing secret.</param>
    /// <param name="tolerance">How far the timestamp may be from now; default 5 minutes.</param>
    /// <param name="now">The current time; default <see cref="DateTimeOffset.UtcNow"/>.</param>
    /// <returns><c>true</c> when the signature is valid and the timestamp recent.</returns>
    public static bool VerifySignatureV1(
        string? rawBody,
        string? timestampHeader,
        string? signatureHeader,
        string? secret,
        TimeSpan? tolerance = null,
        DateTimeOffset? now = null)
        => rawBody is not null &&
           VerifySignatureV1(Encoding.UTF8.GetBytes(rawBody), timestampHeader, signatureHeader, secret, tolerance, now);

    /// <summary>
    /// Deprecated: verifies the previous <c>X-Arquivix-Signature</c> header (<c>sha256=&lt;hex&gt;</c>) against the
    /// raw request body using HMAC-SHA256 and a constant-time comparison.
    /// Use the raw bytes — parsing the JSON first and re-serializing will never match.
    /// </summary>
    /// <param name="rawBody">The exact bytes the server signed.</param>
    /// <param name="signatureHeader">The signature header value, e.g. <c>sha256=8f9b...</c>.</param>
    /// <param name="secret">The webhook signing secret (e.g. <c>whsec_...</c>).</param>
    /// <returns><c>true</c> when the signature is valid.</returns>
    [Obsolete(ObsoleteMessage)]
    public static bool VerifySignature(byte[]? rawBody, string? signatureHeader, string? secret)
    {
        if (rawBody is null || secret is null || secret.Length == 0 || signatureHeader is null)
        {
            return false;
        }

        var match = SignatureRegex().Match(signatureHeader.Trim());
        if (!match.Success)
        {
            return false;
        }

        byte[] received;
        try
        {
            received = Convert.FromHexString(match.Groups[1].Value);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] expected;
        try
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            expected = hmac.ComputeHash(rawBody);
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            return false;
        }

        return received.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(received, expected);
    }

    /// <summary>Verifies a signature header against the UTF-8 bytes of the raw body.</summary>
    /// <param name="rawBody">The exact body the server signed.</param>
    /// <param name="signatureHeader">The signature header value, e.g. <c>sha256=8f9b...</c>.</param>
    /// <param name="secret">The webhook signing secret.</param>
    /// <returns><c>true</c> when the signature is valid.</returns>
    [Obsolete(ObsoleteMessage)]
    public static bool VerifySignature(string? rawBody, string? signatureHeader, string? secret)
        => rawBody is not null &&
           VerifySignature(Encoding.UTF8.GetBytes(rawBody), signatureHeader, secret);
}
