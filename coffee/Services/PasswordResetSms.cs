using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CafeDuaHau.Services;

public sealed class PasswordResetSms(HttpClient client, IConfiguration configuration,
    PasswordResetRequests requests, ILogger<PasswordResetSms> logger)
{
    private string? ServiceSid => configuration["PasswordResetSms:ServiceSid"];
    private string? ApiKey => configuration["PasswordResetSms:ApiKey"];
    private string? ApiSecret => configuration["PasswordResetSms:ApiSecret"];

    public bool Configured => new[] { ServiceSid, ApiKey, ApiSecret }
        .All(value => !string.IsNullOrWhiteSpace(value));

    public async Task<string?> SendAsync(string phone, CancellationToken cancellationToken)
    {
        using var result = await PostAsync("Verifications",
            new Dictionary<string, string> { ["To"] = "+84" + phone[1..], ["Channel"] = "sms" }, cancellationToken);
        return ReadField(result, "sid");
    }

    public async Task<bool> VerifyAsync(string sid, string code, CancellationToken cancellationToken)
    {
        using var result = await PostAsync("VerificationCheck",
            new Dictionary<string, string> { ["VerificationSid"] = sid, ["Code"] = code }, cancellationToken);
        return ReadField(result, "status") == "approved";
    }

    private static string? ReadField(JsonDocument? result, string field) =>
        result?.RootElement is { ValueKind: JsonValueKind.Object } root
        && root.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;

    private async Task<JsonDocument?> PostAsync(string action, Dictionary<string, string> fields, CancellationToken cancellationToken)
    {
        if (!Configured)
            return null;

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://verify.twilio.com/v2/Services/{Uri.EscapeDataString(ServiceSid!)}/{action}");
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ApiKey}:{ApiSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new FormUrlEncodedContent(fields);

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

            var status = (int)response.StatusCode;
            if (status is 401 or 403 or >= 500)
                requests.MarkSmsUnavailable();
            if (action == "Verifications" || status is 401 or 403 or >= 500)
                logger.LogWarning("Twilio Verify {Action} returned HTTP {Status}.", action, status);
            return null;
        }
        catch (HttpRequestException) { }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        catch (JsonException) { }

        requests.MarkSmsUnavailable();
        logger.LogWarning("Twilio Verify {Action} returned no usable response.", action);
        return null;
    }
}
