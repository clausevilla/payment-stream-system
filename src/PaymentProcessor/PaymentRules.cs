namespace PaymentProcessor;

public static class PaymentRules
{
    public const decimal MaxAmount = 50_000m;

    public static string Decide(decimal amount) => amount > MaxAmount ? "Failed" : "Completed";
}