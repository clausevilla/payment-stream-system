using System.Text.Json;
using Confluent.Kafka;

namespace PaymentProcessor;

public class Worker(ILogger<Worker> logger, IConfiguration config) : BackgroundService
{
    //Deserializes JSON into C# record to process business logic
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Consume() blocks, so run the loop on its own thread to avoid blocking host startup
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => RunAsync(stoppingToken), stoppingToken);

    private async Task RunAsync(CancellationToken ct)
    {
        var bootstrap = config["Kafka:BootstrapServers"] ?? "localhost:9092";

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = bootstrap,
            GroupId = "payment-processor",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };
        var producerConfig = new ProducerConfig { BootstrapServers = bootstrap };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        using var producer = new ProducerBuilder<string, string>(producerConfig).Build();
        consumer.Subscribe("payments.created"); // Creates a consumer subscribed to payments.created

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = consumer.Consume(ct);
                
                if (!PaymentEventParser.TryParse(result.Message.Value, out var created) || created is null)
                {
                    logger.LogWarning("Invalid message at {Offset}; sending to dead-letter topic", result.TopicPartitionOffset);
                    await producer.ProduceAsync("payments.created.dlq", new Message<string, string>
                    {
                        Key = result.Message.Key,
                        Value = result.Message.Value
                    }, ct);
                    consumer.Commit(result);
                    continue;
                }

                logger.LogInformation("Processing payment {Id} for {Amount} {Currency}",
                    created.PaymentId, created.Amount, created.Currency);

                await Task.Delay(2000, ct); // simulate real work

                var status = PaymentRules.Decide(created.Amount);
                var processed = new PaymentProcessed(created.PaymentId, status, DateTime.UtcNow);

                await producer.ProduceAsync("payments.processed", new Message<string, string>
                {
                    Key = result.Message.Key,
                    Value = JsonSerializer.Serialize(processed, Json)
                }, ct);

                consumer.Commit(result); // only after the result has been published
                logger.LogInformation("Payment {Id} -> {Status}", created.PaymentId, status);
            }
        }
        catch (OperationCanceledException) {}
        finally
        {
            consumer.Close();
        }
    }
}