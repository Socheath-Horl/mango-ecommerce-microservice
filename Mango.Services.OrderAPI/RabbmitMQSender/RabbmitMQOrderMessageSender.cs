using Newtonsoft.Json;
using RabbitMQ.Client;
using System.Text;

namespace Mango.Services.OrderAPI.RabbmitMQSender
{
    public class RabbmitMQOrderMessageSender : IRabbmitMQOrderMessageSender
    {

        private readonly string _hostName;
        private readonly string _username;
        private readonly string _password;

        private IConnection _connection;

        private const string OrderCreated_RewardsUpdateQueue = "RewardsUpdateQueue";
        private const string OrderCreated_EmailUpdateQueue = "EmailUpdateQueue";

        public RabbmitMQOrderMessageSender()
        {
            _hostName = "localhost";
            _username = "guest";
            _password = "guest";
        }

        public async Task SendMessage(object message, string exchangeName)
        {
            if (await ConnectionExists())
            {
                await using var channel = await _connection.CreateChannelAsync();

                await channel.ExchangeDeclareAsync(
                    exchange: exchangeName,
                    type: ExchangeType.Direct,
                    durable: false
                );

                await channel.QueueDeclareAsync(
                    queue: OrderCreated_EmailUpdateQueue,
                    durable: false,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                await channel.QueueDeclareAsync(
                    queue: OrderCreated_RewardsUpdateQueue,
                    durable: false,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                await channel.QueueBindAsync(
                    queue: OrderCreated_EmailUpdateQueue,
                    exchange: exchangeName,
                    routingKey: "EmailUpdate"
                );

                await channel.QueueBindAsync(
                    queue: OrderCreated_RewardsUpdateQueue,
                    exchange: exchangeName,
                    routingKey: "RewardsUpdate"
                );

                var json = JsonConvert.SerializeObject(message);
                var body = Encoding.UTF8.GetBytes(json);

                // publish to both queues via routing keys
                await channel.BasicPublishAsync(
                    exchange: exchangeName,
                    routingKey: "EmailUpdate",
                    body: body
                );

                await channel.BasicPublishAsync(
                    exchange: exchangeName,
                    routingKey: "RewardsUpdate",
                    body: body
                );
            }
        }

        private async Task CreateConnection()
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _hostName,
                    UserName = _username,
                    Password = _password
                };

                _connection = await factory.CreateConnectionAsync();
            }
            catch (Exception)
            {
                // log if needed
            }
        }

        private async Task<bool> ConnectionExists()
        {
            if (_connection != null)
            {
                return true;
            }

            await CreateConnection();
            return _connection != null;
        }
    }
}
