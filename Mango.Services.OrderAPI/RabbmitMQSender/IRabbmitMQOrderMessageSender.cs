namespace Mango.Services.OrderAPI.RabbmitMQSender
{
    public interface IRabbmitMQOrderMessageSender
    {
        Task SendMessage(object message, string exchangeName);
    }
}
