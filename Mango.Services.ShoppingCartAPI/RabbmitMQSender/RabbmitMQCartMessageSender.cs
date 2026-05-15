using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace Mango.Services.ShoppingCartAPI.RabbmitMQSender
{
    public class RabbmitMQCartMessageSender : IRabbmitMQCartMessageSender
    {

        private readonly string _hostName;
        private readonly string _username;
        private readonly string _password;

        private IConnection _connection;

        public RabbmitMQCartMessageSender()
        {
            _hostName = "localhost";
            _username = "guest";
            _password = "guest";
        }

        public async Task SendMessage(object message, string queueName)
        {
            if (await ConnectionExists())
            {
                await using var channel = await _connection.CreateChannelAsync();

                await channel.QueueDeclareAsync(
                    queue: queueName,
                    durable: false,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                var json = JsonSerializer.Serialize(message);
                var body = Encoding.UTF8.GetBytes(json);

                await channel.BasicPublishAsync(
                    exchange: "",
                    routingKey: queueName,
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
                // optional: log error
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
