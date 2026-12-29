using System.Text.Json;
using Api.Events;
using Api.Models;
using Confluent.Kafka;

namespace Api.Services;

public class PaymentEventPublisher : IPaymentEventPublisher, IDisposable    // Kafka producer, publishes "payment created" event
//Flushes on shutdown (unsent messages are pushed out before closing the client)
{
    private const string Topic = "payments.created";
    private readonly IProducer<string, string> _producer;

    public PaymentEventPublisher(IConfiguration config)
    {
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            MessageTimeoutMs = 5000 // fail fast if Kafka is down, instead of hanging
        };
        _producer = new ProducerBuilder<string, string>(producerConfig).Build();
    }

    public async Task PublishPaymentCreatedAsync(Payment payment)
    {  
        var evt = new PaymentCreated(
            payment.Id, payment.Sender, payment.Receiver,
            payment.Amount, payment.Currency, payment.CreatedAt);

        // Sends the JSON string message to the topic and waits until Kafka confirms it was accepted.
        await _producer.ProduceAsync(Topic, new Message<string, string>
        {
            Key = payment.Id.ToString(), 
            Value = JsonSerializer.Serialize(evt, new JsonSerializerOptions(JsonSerializerDefaults.Web)) //Turns C# event obj into JSON string
        });
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}