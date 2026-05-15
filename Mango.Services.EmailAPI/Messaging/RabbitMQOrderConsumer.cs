using Mango.Services.EmailAPI.Models.Dto;
using Mango.Services.EmailAPI.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Mango.Services.EmailAPI.Messaging
{
    public class RabbitMQOrderConsumer : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        private IConnection _connection;
        private IChannel _channel;

        private string ExchangeName = "";
        private const string OrderCreated_EmailUpdateQueue = "EmailUpdateQueue";

        public RabbitMQOrderConsumer(IConfiguration configuration, EmailService emailService)
        {
            _configuration = configuration;
            _emailService = emailService;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            ExchangeName = _configuration.GetValue<string>("TopicAndQueueNames:OrderCreatedTopic");

            var factory = new ConnectionFactory
            {
                HostName = "localhost",
                UserName = "guest",
                Password = "guest",
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Direct
            );

            await _channel.QueueDeclareAsync(
                queue: OrderCreated_EmailUpdateQueue,
                durable: false,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            await _channel.QueueBindAsync(
                queue: OrderCreated_EmailUpdateQueue,
                exchange: ExchangeName,
                routingKey: "EmailUpdate"
            );

            await base.StartAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var content = Encoding.UTF8.GetString(ea.Body.ToArray());

                    var rewardsMessage = JsonSerializer.Deserialize<RewardsMessage>(content);

                    await HandleMessage(rewardsMessage);

                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch
                {
                    // optional: dead-letter / retry logic
                }
            };

            await _channel.BasicConsumeAsync(
                queue: OrderCreated_EmailUpdateQueue,
                autoAck: false,
                consumer: consumer
            );

            await Task.CompletedTask;
        }

        private async Task HandleMessage(RewardsMessage rewardsMessage)
        {
            await _emailService.LogOrderPlaced(rewardsMessage);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_channel != null)
                await _channel.CloseAsync();

            if (_connection != null)
                await _connection.CloseAsync();

            await base.StopAsync(cancellationToken);
        }
    }
}

