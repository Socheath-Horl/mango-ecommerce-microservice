namespace Mango.Services.ShoppingCartAPI.RabbmitMQSender
{
    public interface IRabbmitMQCartMessageSender
    {
        Task SendMessage(Object message, string queueName);
    }
}
