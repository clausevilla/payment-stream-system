namespace Api.Events;

public record PaymentProcessed(Guid PaymentId, string Status, DateTime ProcessedAt);