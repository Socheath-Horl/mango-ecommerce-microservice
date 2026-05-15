using Mango.Services.RewardAPI.Models.Dtos;
using Mango.Services.RewardAPI.Services;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace Mango.Services.EmailAPI.Messaging
{
    public class RabbitMQOrderConsumer : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly RewardService _rewardService;

        private IConnection _connection;
        private IChannel _channel;

        private const string OrderCreated_RewardsUpdateQueue = "RewardsUpdateQueue";
        private string _exchangeName = "";

        public RabbitMQOrderConsumer(IConfiguration configuration, RewardService rewardService)
        {
            _configuration = configuration;
            _rewardService = rewardService;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _exchangeName = _configuration.GetValue<string>("TopicAndQueueNames:OrderCreatedTopic");

            var factory = new ConnectionFactory
            {
                HostName = "localhost",
                UserName = "guest",
                Password = "guest",
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(
                exchange: _exchangeName,
                type: ExchangeType.Direct
            );

            await _channel.QueueDeclareAsync(
                queue: OrderCreated_RewardsUpdateQueue,
                durable: false,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            await _channel.QueueBindAsync(
                queue: OrderCreated_RewardsUpdateQueue,
                exchange: _exchangeName,
                routingKey: "RewardsUpdate"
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

                    var rewardsMessage = JsonConvert.DeserializeObject<RewardsMessage>(content);

                    await HandleMessage(rewardsMessage);

                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch
                {
                    // optional: log / retry / dead-letter
                }
            };

            await _channel.BasicConsumeAsync(
                queue: OrderCreated_RewardsUpdateQueue,
                autoAck: false,
                consumer: consumer
            );

            await Task.CompletedTask;
        }

        private async Task HandleMessage(RewardsMessage rewardsMessage)
        {
            await _rewardService.UpdateRewards(rewardsMessage);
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
