namespace PaymentProcessor;

public record PaymentCreated(Guid PaymentId, string Sender, string Receiver,
    decimal Amount, string Currency, DateTime CreatedAt);

public record PaymentProcessed(Guid PaymentId, string Status, DateTime ProcessedAt);