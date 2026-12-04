
using System.Text.Json;
using Confluent.Kafka;
using Npgsql;

namespace EduHub.EmailWorker;

/// <summary>
/// Consumes registration-created and simulates sending confirmation emails.
/// Delivery is at-least-once, so the handler must be idempotent.
/// </summary>
public sealed class EmailWorker(
    IConfiguration config,
    NpgsqlDataSource db,
    ILogger<EmailWorker> log)
    : BackgroundService
{
    // Remember processed registration IDs during this worker lifetime.
    private readonly HashSet<int> _handledRegistrationIds = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the host complete its startup path first.
        await Task.Yield();

        var topic = config["Kafka:Topic"] ?? "registration-created";

        var cfg = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId = config["Kafka:GroupId"] ?? "email-service",

            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest
        };

        using var consumer = new ConsumerBuilder<string, string>(cfg).Build();

        consumer.Subscribe(topic);

        log.LogInformation(
            "Email Worker started. Group: {GroupId}, Topic: {Topic}",
            cfg.GroupId,
            topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);

                RegistrationCreated? evt;

                try
                {
                    evt = JsonSerializer.Deserialize<RegistrationCreated>(
                        result.Message.Value,
                        JsonSerializerOptions.Web);
                }
                catch (JsonException ex)
                {
                    log.LogError(
                        ex,
                        "Cannot deserialize Kafka message at {TopicPartitionOffset}",
                        result.TopicPartitionOffset);

                    consumer.Commit(result);
                    continue;
                }

                if (evt is null)
                {
                    log.LogWarning(
                        "Empty registration event at {TopicPartitionOffset}",
                        result.TopicPartitionOffset);

                    consumer.Commit(result);
                    continue;
                }

                // Process the event before committing its offset.
                await HandleAsync(evt);

                // Commit only after processing.
                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            log.LogInformation("Email Worker is stopping.");
        }
        finally
        {
            consumer.Close();
            log.LogInformation("Email Worker stopped.");
        }
    }

    private Task HandleAsync(RegistrationCreated evt)
    {
        // Skip duplicated events.
        if (!_handledRegistrationIds.Add(evt.RegistrationId))
        {
            log.LogInformation(
                "Bỏ qua sự kiện trùng: registrationId={RegistrationId} (đã xử lý trước đó)",
                evt.RegistrationId);

            return Task.CompletedTask;
        }

        // Simulate sending confirmation email.
        log.LogInformation(
            "Gửi email xác nhận: registrationId={RegistrationId} tới {Email}, khóa \"{CourseTitle}\"",
            evt.RegistrationId,
            evt.MemberEmail,
            evt.CourseTitle);

        return Task.CompletedTask;
    }

    // Database data source for optional persistent email_log idempotency.
    private NpgsqlDataSource Database => db;
}
