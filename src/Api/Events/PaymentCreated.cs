namespace Api.Events;
// C# record that holds the fields inside each message.
public record PaymentCreated(
    Guid PaymentId,
    string Sender,
    string Receiver,
    decimal Amount,
    string Currency,
    DateTime CreatedAt);