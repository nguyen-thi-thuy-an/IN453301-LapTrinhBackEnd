
using System.Text.Json;
using Confluent.Kafka;

namespace EduHub.MiniApi.Messaging;

/// <summary>
/// Event published after a registration has been saved.
/// </summary>
public record RegistrationCreated(
    int RegistrationId,
    int MemberId,
    string MemberEmail,
    int CourseId,
    string CourseTitle,
    DateTimeOffset OccurredAt
);

public interface IRegistrationEventPublisher
{
    Task PublishAsync(
        RegistrationCreated evt,
        CancellationToken ct = default
    );
}

/// <summary>
/// Kafka producer wrapper; register it as a singleton.
/// </summary>
public sealed class KafkaRegistrationEventPublisher
    : IRegistrationEventPublisher, IDisposable
{
    private readonly string _topic;
    private readonly ILogger<KafkaRegistrationEventPublisher> _log;
    private readonly IProducer<string, string> _producer;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public KafkaRegistrationEventPublisher(
        IConfiguration config,
        ILogger<KafkaRegistrationEventPublisher> log)
    {
        _log = log;

        _topic = config["Kafka:Topic"] ?? "registration-created";

        var producerConfig = new ProducerConfig
        {
            BootstrapServers =
                config["Kafka:BootstrapServers"] ?? "localhost:9092",

            Acks = Acks.All,

            MessageTimeoutMs = 5000
        };

        _producer = new ProducerBuilder<string, string>(
            producerConfig
        ).Build();
    }

    public async Task PublishAsync(
        RegistrationCreated evt,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(evt);

        var message = new Message<string, string>
        {
            Key = evt.MemberId.ToString(),
            Value = JsonSerializer.Serialize(evt, JsonOptions)
        };

        await _producer.ProduceAsync(
            _topic,
            message,
            ct
        );

        _log.LogInformation(
            "Registration event {RegistrationId} published to topic {Topic}",
            evt.RegistrationId,
            _topic
        );
    }

    public void Dispose()
    {
        // Flush buffered messages before disposing the producer.
        var remaining = _producer.Flush(TimeSpan.FromSeconds(10));

        if (remaining > 0)
        {
            _log.LogWarning(
                "{Count} Kafka message(s) were not delivered before shutdown",
                remaining
            );
        }

        _producer.Dispose();
    }
}
