using System.Text.Json;
using Confluent.Kafka;
using CompraProgramada.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CompraProgramada.Infrastructure.Services;

public class KafkaProducerService : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducerService> _logger;
    private const string TopicIRDedoDuro = "ir-dedo-duro";
    private const string TopicIRVenda = "ir-venda";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public KafkaProducerService(IConfiguration configuration, ILogger<KafkaProducerService> logger)
    {
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = configuration.GetValue<string>("Kafka:BootstrapServers") ?? "localhost:9092",
            Acks = Acks.All,
            EnableIdempotence = true
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublicarIRDedoDuroAsync(object mensagem)
    {
        try
        {
            var json = JsonSerializer.Serialize(mensagem, _jsonOptions);
            var message = new Message<string, string>
            {
                Key = Guid.NewGuid().ToString(),
                Value = json
            };

            var result = await _producer.ProduceAsync(TopicIRDedoDuro, message);
            _logger.LogInformation(
                "Mensagem IR Dedo-Duro publicada no tópico {Topico}, partition {Partition}, offset {Offset}",
                TopicIRDedoDuro, result.Partition.Value, result.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex, "Erro ao publicar mensagem IR Dedo-Duro no Kafka");
            throw;
        }
    }

    public async Task PublicarIRVendaAsync(object mensagem)
    {
        try
        {
            var json = JsonSerializer.Serialize(mensagem, _jsonOptions);
            var message = new Message<string, string>
            {
                Key = Guid.NewGuid().ToString(),
                Value = json
            };

            var result = await _producer.ProduceAsync(TopicIRVenda, message);
            _logger.LogInformation(
                "Mensagem IR Venda publicada no tópico {Topico}, partition {Partition}, offset {Offset}",
                TopicIRVenda, result.Partition.Value, result.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex, "Erro ao publicar mensagem IR Venda no Kafka");
            throw;
        }
    }

    public void Dispose()
    {
        _producer?.Dispose();
    }
}
