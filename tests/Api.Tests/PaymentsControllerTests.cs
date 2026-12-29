using Api.Controllers;
using Api.Models;
using Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests;

public class FakePublisher(bool fail = false) : IPaymentEventPublisher
{
    public List<Payment> Published { get; } = [];

    public Task PublishPaymentCreatedAsync(Payment payment)
    {
        if (fail) throw new InvalidOperationException("Kafka is down");
        Published.Add(payment);
        return Task.CompletedTask;
    }
}

public class PaymentsControllerTests
{
    private static CreatePaymentRequest ValidRequest() => new()
    {
        Sender = "Alice", Receiver = "Bob", Amount = 250, Currency = "SEK"
    };

    private static PaymentsController NewController(PaymentStore store, IPaymentEventPublisher publisher) =>
        new(store, publisher, NullLogger<PaymentsController>.Instance);

    [Fact]
    public async Task Create_Success_StoresPendingPaymentAndPublishesEvent()
    {
        var store = new PaymentStore();
        var publisher = new FakePublisher();

        var result = await NewController(store, publisher).Create(ValidRequest());

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var payment = Assert.IsType<Payment>(created.Value);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Single(store.GetAll());
        Assert.Equal(payment.Id, Assert.Single(publisher.Published).Id);
    }

    [Fact]
    public async Task Create_WhenPublishFails_ReturnsServiceUnavailable_AndLeavesNoOrphanPayment()
    {
        var store = new PaymentStore();

        var result = await NewController(store, new FakePublisher(fail: true)).Create(ValidRequest());

        var response = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(503, response.StatusCode);
        Assert.Empty(store.GetAll());
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNotFound()
    {
        var controller = NewController(new PaymentStore(), new FakePublisher());

        Assert.IsType<NotFoundResult>(controller.GetById(Guid.NewGuid()).Result);
    }
}