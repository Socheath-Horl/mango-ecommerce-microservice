using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace Mango.MessageBus
{
    public class MessageBus : IMessageBus
    {
        private readonly string _hostName;
        private readonly string _username;
        private readonly string _password;

        public MessageBus()
        {
            _hostName = "localhost";
            _password = "guest";
            _username = "guest";
        }

        public async Task PublishMessage(object message, string topic_queue_Name)
        {
            var factory = new ConnectionFactory()
            {
                HostName = _hostName,
                Password = _password,
                UserName = _username
            };

            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            // Declare queue (creates if not exists)
            await channel.QueueDeclareAsync(
                queue: topic_queue_Name,
                durable: false,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            var jsonMessage = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(jsonMessage);

            var properties = new BasicProperties();
            properties.CorrelationId = Guid.NewGuid().ToString();

            await channel.BasicPublishAsync(
                exchange: "", // default exchange
                routingKey: topic_queue_Name,
                mandatory: false,
                basicProperties: properties,
                body: body
            );
        }
    }
}
