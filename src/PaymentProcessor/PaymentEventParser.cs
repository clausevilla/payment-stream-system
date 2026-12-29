using System.Text.Json;

namespace PaymentProcessor;

public static class PaymentEventParser
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static bool TryParse(string? json, out PaymentCreated? created)
    {
        created = null;
        if (string.IsNullOrWhiteSpace(json)) return false;

        try
        {
            created = JsonSerializer.Deserialize<PaymentCreated>(json, Json);
        }
        catch (JsonException)
        {
            return false;
        }

        if (created is null || created.PaymentId == Guid.Empty)
        {
            created = null;
            return false;
        }
        return true;
    }
}