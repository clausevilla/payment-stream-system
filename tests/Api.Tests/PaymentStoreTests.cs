using Api.Models;
using Api.Services;

namespace Api.Tests;

public class PaymentStoreTests
{
    private static CreatePaymentRequest Request(decimal amount = 100) => new()
    {
        Sender = "Alice", Receiver = "Bob", Amount = amount, Currency = "sek"
    };

    [Fact]
    public void Add_CreatesPendingPayment_WithUppercaseCurrency()
    {
        var store = new PaymentStore();

        var payment = store.Add(Request());

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal("SEK", payment.Currency);
        Assert.NotEqual(Guid.Empty, payment.Id);
    }

    [Fact]
    public void Get_ReturnsStoredPayment()
    {
        var store = new PaymentStore();
        var payment = store.Add(Request());

        Assert.Equal(payment, store.Get(payment.Id));
    }

    [Fact]
    public void UpdateStatus_ChangesStatus()
    {
        var store = new PaymentStore();
        var payment = store.Add(Request());

        var updated = store.UpdateStatus(payment.Id, PaymentStatus.Completed);

        Assert.Equal(PaymentStatus.Completed, updated!.Status);
        Assert.Equal(PaymentStatus.Completed, store.Get(payment.Id)!.Status);
    }

    [Fact]
    public void UpdateStatus_UnknownId_ReturnsNull()
    {
        var store = new PaymentStore();

        Assert.Null(store.UpdateStatus(Guid.NewGuid(), PaymentStatus.Failed));
    }
}