using Api.Models;

namespace Api.Services;

public interface IPaymentEventPublisher
{
    Task PublishPaymentCreatedAsync(Payment payment);
}