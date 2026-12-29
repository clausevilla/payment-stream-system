using System.Collections.Concurrent;
using Api.Models;

namespace Api.Services;

//Singleton, shares the same single instance of PaymentStore for all requests
public class PaymentStore
{
    //Protects data from multiple HTTP requests arriving at the same time and clashing
    private readonly ConcurrentDictionary<Guid, Payment> _payments = new();

    public IEnumerable<Payment> GetAll() =>
        _payments.Values.OrderByDescending(p => p.CreatedAt);

    public Payment? Get(Guid id) =>
        _payments.TryGetValue(id, out var payment) ? payment : null;

    public Payment Add(CreatePaymentRequest request)
    {
        var payment = new Payment(
            Guid.NewGuid(),
            request.Sender,
            request.Receiver,
            request.Amount,
            request.Currency.ToUpperInvariant(),
            PaymentStatus.Pending,
            DateTime.UtcNow);

        _payments[payment.Id] = payment;
        return payment;
    }

    // Payment status update
    public Payment? UpdateStatus(Guid id, PaymentStatus status)
    {
        while (_payments.TryGetValue(id, out var current))
        {
            var updated = current with { Status = status }; // creates a modified copy
            if (_payments.TryUpdate(id, updated, current)) return updated;
        }
        return null;
    }
    public bool Remove(Guid id) => _payments.TryRemove(id, out _); // removes payment by ID, returns false if not found
}