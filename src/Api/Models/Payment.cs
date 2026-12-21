using System.ComponentModel.DataAnnotations;

namespace Api.Models;

public enum PaymentStatus { Pending, Completed, Failed }

public record Payment(
    Guid Id, // Globally Unique Identifier
    string Sender,
    string Receiver,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    DateTime CreatedAt);

public class CreatePaymentRequest
{
    [Required] public string Sender { get; init; } = "";
    [Required] public string Receiver { get; init; } = "";
    [Range(0.01, 1_000_000)] public decimal Amount { get; init; }
    [Required, StringLength(3, MinimumLength = 3)] public string Currency { get; init; } = "SEK";
}