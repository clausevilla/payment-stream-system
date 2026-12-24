using System.Text.Json;
using Api.Events;
using Api.Models;
using Confluent.Kafka;

namespace Api.Services;

public class PaymentResultConsumer(
    PaymentStore store,
    IConfiguration config,
    ILogger<PaymentResultConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => Run(stoppingToken), stoppingToken);

    private void Run(CancellationToken ct)
    {
        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId = "api-status-updater",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe("payments.processed");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = consumer.Consume(ct);
                var processed = JsonSerializer.Deserialize<PaymentProcessed>(result.Message.Value, Json);

                if (processed is not null &&
                    Enum.TryParse<PaymentStatus>(processed.Status, out var status))
                {
                    var updated = store.UpdateStatus(processed.PaymentId, status);
                    logger.LogInformation("Payment {Id} -> {Status} (found: {Found})",
                        processed.PaymentId, status, updated is not null);
                }

                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException) { /* normal shutdown */ }
        finally
        {
            consumer.Close();
        }
    }
}